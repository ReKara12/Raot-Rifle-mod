// this mod is made by EfendiRe
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx.Unity.IL2CPP.Hook;
using HarmonyLib;
using Iced.Intel;

namespace RaotRifle.LinuxFix
{
	// BepInEx's hook library puts its jump targets into memory that may belong to someone else. Once the owner
	// writes there, the next hooked call jumps to garbage. These hooks only use memory the system says is free.
	internal static unsafe class Detours
	{
		private const int JUMP_SIZE = 5;

		private const int STUB_SIZE = 16;

		private sealed class Entry
		{
			public byte[] Original;

			public byte[] Jump;
		}

		private static readonly Dictionary<IntPtr, Entry> entries = new Dictionary<IntPtr, Entry>();

		private static PropertyInfo trampoline;

		public static void Install(Harmony harmony)
		{
			Type detour = AccessTools.TypeByName("BepInEx.Unity.IL2CPP.Hook.Dobby.DobbyDetour");
			trampoline = AccessTools.Property(detour.BaseType, "TrampolinePtr");
			foreach (string name in new[] { nameof(PrepareImpl), nameof(ApplyImpl), nameof(UndoImpl) })
			{
				harmony.Patch(AccessTools.Method(detour, name), prefix: new HarmonyMethod(typeof(Detours), name));
			}
		}

		private static bool PrepareImpl(INativeDetour __instance)
		{
			lock (entries)
			{
				var target = (byte*)__instance.OriginalMethodPtr;
				byte* stub = NearMemory.Allocate(target, STUB_SIZE);
				stub[0] = 0xFF;
				stub[1] = 0x25;
				*(int*)(stub + 2) = 0;
				*(long*)(stub + 6) = __instance.DetourMethodPtr;

				byte* copy = MoveStart(target, out int length);
				var entry = new Entry { Original = new byte[length], Jump = new byte[length] };
				Marshal.Copy((IntPtr)target, entry.Original, 0, length);
				Array.Fill(entry.Jump, (byte)0xCC);
				entry.Jump[0] = 0xE9;
				BitConverter.GetBytes((int)(stub - (target + JUMP_SIZE))).CopyTo(entry.Jump, 1);
				entries[(IntPtr)target] = entry;
				trampoline.SetValue(__instance, (nint)copy);
			}
			return false;
		}

		private static bool ApplyImpl(INativeDetour __instance)
		{
			NearMemory.WriteCode((byte*)__instance.OriginalMethodPtr, entries[__instance.OriginalMethodPtr].Jump);
			return false;
		}

		private static bool UndoImpl(INativeDetour __instance)
		{
			NearMemory.WriteCode((byte*)__instance.OriginalMethodPtr, entries[__instance.OriginalMethodPtr].Original);
			return false;
		}

		// Copies the instructions the jump overwrites and continues behind them.
		private static byte* MoveStart(byte* target, out int length)
		{
			var decoder = Decoder.Create(64, new UnsafeReader(target));
			decoder.IP = (ulong)target;
			var moved = new List<Instruction>();
			length = 0;
			bool ended = false;
			while (length < JUMP_SIZE)
			{
				Instruction i = decoder.Decode();
				if (i.IsInvalid || (ended && i.Mnemonic != Mnemonic.Int3 && i.Mnemonic != Mnemonic.Nop))
				{
					throw new NotSupportedException("Function at 0x" + ((long)target).ToString("X") + " is too short to hook");
				}
				length += i.Length;
				if (!ended)
				{
					moved.Add(i);
				}
				ended = ended || i.FlowControl == FlowControl.Return || i.FlowControl == FlowControl.UnconditionalBranch || i.FlowControl == FlowControl.IndirectBranch;
			}
			if (!ended)
			{
				moved.Add(Instruction.CreateBranch(Iced.Intel.Code.Jmp_rel32_64, (ulong)(target + length)));
			}
			const int size = 128;
			byte* copy = NearMemory.Allocate(target, size);
			var writer = new BytesWriter();
			if (!BlockEncoder.TryEncode(64, new InstructionBlock(writer, moved, (ulong)copy), out string error, out _) || writer.Bytes.Count > size)
			{
				throw new NotSupportedException("Function at 0x" + ((long)target).ToString("X") + " cannot be moved: " + error);
			}
			Marshal.Copy(writer.Bytes.ToArray(), 0, (IntPtr)copy, writer.Bytes.Count);
			return copy;
		}

		private sealed class UnsafeReader : CodeReader
		{
			private byte* at;

			public UnsafeReader(byte* start)
			{
				at = start;
			}

			public override int ReadByte() => *at++;
		}

		private sealed class BytesWriter : CodeWriter
		{
			public readonly List<byte> Bytes = new List<byte>();

			public override void WriteByte(byte value) => Bytes.Add(value);
		}
	}

	internal static unsafe class NearMemory
	{
		private const int READ = 1;

		private const int WRITE = 2;

		private const int EXEC = 4;

		private const int PRIVATE = 0x2;

		private const int ANONYMOUS = 0x20;

		// Fails instead of replacing memory in use. Older kernels take the address as a hint, hence the check below.
		private const int FIXED_NOREPLACE = 0x100000;

		private const long BLOCK = 0x10000;

		// A jump reaches 2 GB; the rest is room for the data the moved code refers to.
		private const long REACH = 0x60000000;

		private sealed class Block
		{
			public long Start;

			public long Used;
		}

		private static readonly List<Block> blocks = new List<Block>();

		[DllImport("libc.so.6", SetLastError = true)]
		private static extern IntPtr mmap(IntPtr address, UIntPtr length, int protection, int flags, int file, long offset);

		[DllImport("libc.so.6", SetLastError = true)]
		private static extern int munmap(IntPtr address, UIntPtr length);

		[DllImport("libc.so.6", SetLastError = true)]
		private static extern int mprotect(IntPtr address, UIntPtr length, int protection);

		public static byte* Allocate(byte* near, int size)
		{
			long at = (long)near;
			Block block = blocks.FirstOrDefault(b => Math.Abs(b.Start - at) < REACH && b.Used + size <= BLOCK);
			if (block == null)
			{
				block = new Block { Start = Reserve(at) };
				blocks.Add(block);
			}
			long result = block.Start + block.Used;
			block.Used += (size + 15) & ~15;
			return (byte*)result;
		}

		private static long Reserve(long near)
		{
			foreach (long address in Gaps().Select(g => Math.Clamp(near, g.start, g.end - BLOCK) & ~(BLOCK - 1)).Where(a => Math.Abs(a - near) < REACH).OrderBy(a => Math.Abs(a - near)))
			{
				var result = (long)mmap((IntPtr)address, (UIntPtr)BLOCK, READ | WRITE | EXEC, PRIVATE | ANONYMOUS | FIXED_NOREPLACE, -1, 0);
				if (result == address)
				{
					return result;
				}
				if (result != -1)
				{
					munmap((IntPtr)result, (UIntPtr)BLOCK);
				}
			}
			throw new OutOfMemoryException("No free memory near the game code");
		}

		private static List<(long start, long end)> Gaps()
		{
			var gaps = new List<(long, long)>();
			long last = 0x10000;
			foreach (string line in File.ReadAllLines("/proc/self/maps"))
			{
				string[] range = line.Substring(0, line.IndexOf(' ')).Split('-');
				ulong start = Convert.ToUInt64(range[0], 16);
				ulong end = Convert.ToUInt64(range[1], 16);
				if (end > long.MaxValue)
				{
					break;
				}
				if ((long)start - last >= 4 * BLOCK)
				{
					gaps.Add((last + BLOCK, (long)start - BLOCK));
				}
				last = (long)end;
			}
			return gaps;
		}

		public static void WriteCode(byte* target, byte[] code)
		{
			long page = Environment.SystemPageSize;
			long start = (long)target & ~(page - 1);
			var length = (UIntPtr)(((long)target + code.Length - start + page - 1) & ~(page - 1));
			if (mprotect((IntPtr)start, length, READ | WRITE | EXEC) != 0)
			{
				throw new InvalidOperationException("mprotect failed: " + Marshal.GetLastWin32Error());
			}
			Marshal.Copy(code, 0, (IntPtr)target, code.Length);
			mprotect((IntPtr)start, length, READ | EXEC);
		}
	}
}
