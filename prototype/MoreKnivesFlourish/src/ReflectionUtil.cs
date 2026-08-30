using System;
using System.Reflection;

namespace HowToFish.MoreKnives;

internal static class ReflectionUtil
{
	public static FieldInfo FindField(Type type, string name)
	{
		Type type2 = type;
		while (type2 != null)
		{
			FieldInfo field = type2.GetField(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field;
			}
			type2 = type2.BaseType;
		}
		throw new MissingFieldException(type.FullName, name);
	}

	public static T Get<T>(object instance, string name)
	{
		return (T)FindField(instance.GetType(), name).GetValue(instance);
	}

	public static void Set(object instance, string name, object value)
	{
		FindField(instance.GetType(), name).SetValue(instance, value);
	}

	public static void Invoke(object instance, string name, params object[] arguments)
	{
		Type[] array = new Type[(arguments != null) ? arguments.Length : 0];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = ((arguments[i] == null) ? null : arguments[i].GetType());
		}
		Type type = instance.GetType();
		while (type != null)
		{
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (!(methodInfo.Name != name) && parameters.Length == array.Length)
				{
					bool flag = true;
					for (int k = 0; k < parameters.Length; k++)
					{
						flag &= array[k] == null || parameters[k].ParameterType.IsAssignableFrom(array[k]);
					}
					if (flag)
					{
						methodInfo.Invoke(instance, arguments);
						return;
					}
				}
			}
			type = type.BaseType;
		}
		throw new MissingMethodException(instance.GetType().FullName, name);
	}
}
