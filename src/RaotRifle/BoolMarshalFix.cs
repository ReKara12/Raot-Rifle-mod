// this mod is made by EfendiRe
using System;
using System.Linq;
using System.Runtime.InteropServices;
using HarmonyLib;
using Mono.Cecil;
using MonoMod.Utils;

namespace RaotRifle
{
	// MelonLoader 0.5.7 marshals bool as 4 bytes, IL2CPP uses 1. Must run before the other patches.
	internal static class BoolMarshalFix
	{
		private static int counter;

		public static void Apply(HarmonyLib.Harmony harmony)
		{
			var target = AccessTools.Method(typeof(DelegateTypeFactory), nameof(DelegateTypeFactory.CreateDelegateType), new[] { typeof(Type), typeof(Type[]), typeof(CallingConvention?) });
			harmony.Patch(target, prefix: new HarmonyMethod(typeof(BoolMarshalFix), nameof(Prefix)));
		}

		private static bool IsBool(Type t)
		{
			return t == typeof(bool) || (t.IsByRef && t.GetElementType() == typeof(bool));
		}

		private static bool Prefix(Type returnType, Type[] argTypes, CallingConvention? convention, ref Type __result)
		{
			if (convention != CallingConvention.Cdecl || (returnType != typeof(bool) && !argTypes.Any(IsBool)))
			{
				return true;
			}
			try
			{
				__result = Build(returnType, argTypes, convention.Value);
				return false;
			}
			catch (Exception e)
			{
				Mod.Log.Error("Bool marshaling fix: " + e.Message);
				return true;
			}
		}

		private static Type Build(Type returnType, Type[] argTypes, CallingConvention convention)
		{
			counter++;
			string name = "RaotBoolDTF" + counter;
			AssemblyDefinition assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(name, new Version(1, 0)), name, ModuleKind.Dll);
			ModuleDefinition module = assembly.MainModule;
			TypeDefinition type = new TypeDefinition("", name, Mono.Cecil.TypeAttributes.Public | Mono.Cecil.TypeAttributes.Sealed)
			{
				BaseType = module.ImportReference(typeof(MulticastDelegate))
			};
			module.Types.Add(type);
			CustomAttribute attribute = new CustomAttribute(module.ImportReference(typeof(UnmanagedFunctionPointerAttribute).GetConstructor(new[] { typeof(CallingConvention) })));
			attribute.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(typeof(CallingConvention)), convention));
			type.CustomAttributes.Add(attribute);
			MethodDefinition ctor = new MethodDefinition(".ctor", Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.HideBySig | Mono.Cecil.MethodAttributes.RTSpecialName, module.ImportReference(typeof(void)))
			{
				ImplAttributes = Mono.Cecil.MethodImplAttributes.CodeTypeMask
			};
			ctor.Parameters.Add(new ParameterDefinition(module.ImportReference(typeof(object))));
			ctor.Parameters.Add(new ParameterDefinition(module.ImportReference(typeof(IntPtr))));
			type.Methods.Add(ctor);
			MethodDefinition invoke = new MethodDefinition("Invoke", Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.Virtual | Mono.Cecil.MethodAttributes.HideBySig, module.ImportReference(returnType))
			{
				ImplAttributes = Mono.Cecil.MethodImplAttributes.CodeTypeMask
			};
			if (returnType == typeof(bool))
			{
				invoke.MethodReturnType.MarshalInfo = new MarshalInfo(NativeType.U1);
				invoke.MethodReturnType.Attributes |= Mono.Cecil.ParameterAttributes.HasFieldMarshal;
			}
			foreach (Type arg in argTypes)
			{
				ParameterDefinition parameter = new ParameterDefinition(module.ImportReference(arg));
				if (IsBool(arg))
				{
					parameter.MarshalInfo = new MarshalInfo(NativeType.U1);
					parameter.Attributes |= Mono.Cecil.ParameterAttributes.HasFieldMarshal;
				}
				invoke.Parameters.Add(parameter);
			}
			type.Methods.Add(invoke);
			return ReflectionHelper.Load(module).GetType(name);
		}
	}
}
