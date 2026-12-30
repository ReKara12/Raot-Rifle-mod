// this mod is made by EfendiRe
using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using MelonLoader;
using UnhollowerBaseLib;

namespace RaotRifle
{
	// For types whose wrapper cannot be loaded and methods Harmony cannot patch.
	internal static unsafe class Il2CppRaw
	{
#if LINUX
		private static readonly System.Collections.Generic.List<object> hooks = new System.Collections.Generic.List<object>();

#endif
		private static IntPtr Find(IntPtr obj, string name, Func<IntPtr, IntPtr> lookup)
		{
			for (IntPtr type = IL2CPP.il2cpp_object_get_class(obj); type != IntPtr.Zero; type = IL2CPP.il2cpp_class_get_parent(type))
			{
				IntPtr found = lookup(type);
				if (found != IntPtr.Zero)
				{
					return found;
				}
			}
			throw new MissingMemberException("IL2CPP member not found: " + name);
		}

		private static byte* Address(Il2CppObjectBase o, string field)
		{
			return (byte*)o.Pointer + IL2CPP.il2cpp_field_get_offset(Find(o.Pointer, field, type => IL2CPP.il2cpp_class_get_field_from_name(type, field)));
		}

		public static void SetInt(Il2CppObjectBase o, string field, int value)
		{
			*(int*)Address(o, field) = value;
		}

		public static IntPtr GetRef(Il2CppObjectBase o, string field)
		{
			return *(IntPtr*)Address(o, field);
		}

		public static void SetRef(Il2CppObjectBase o, string field, IntPtr value)
		{
			IL2CPP.il2cpp_gc_wbarrier_set_field(o.Pointer, (IntPtr)Address(o, field), value);
		}

		public static void InvokeBool(Il2CppObjectBase o, string method, bool value)
		{
			IntPtr m = Find(o.Pointer, method, type => IL2CPP.il2cpp_class_get_method_from_name(type, method, 1));
			void** args = stackalloc void*[1];
			args[0] = &value;
			IntPtr exc = IntPtr.Zero;
			IL2CPP.il2cpp_runtime_invoke(m, o.Pointer, args, ref exc);
			Il2CppException.RaiseExceptionIfNecessary(exc);
		}

		public static T Hook<T>(Type type, string method, T detour) where T : Delegate
		{
			var field = UnhollowerUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(AccessTools.Method(type, method));
			IntPtr target = *(IntPtr*)(IntPtr)field.GetValue(null);
#if LINUX
			hooks.Add(BepInEx.Unity.IL2CPP.Hook.INativeDetour.CreateAndApply(target, detour, out T original));
			return original;
#else
			MelonUtils.NativeHookAttach((IntPtr)(&target), Marshal.GetFunctionPointerForDelegate(detour));
			return Marshal.GetDelegateForFunctionPointer<T>(target);
#endif
		}
	}
}
