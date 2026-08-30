using System;
using System.Reflection;

namespace HowToFish.KnifeFramework
{
    /// <summary>Internal reflection boundary for game-private fields. Resolution begins at the runtime type and walks all base types.</summary>
    internal static class ReflectionUtil
    {
        internal static FieldInfo FindField(Type runtimeType, string fieldName)
        {
            if (runtimeType == null) throw new ArgumentNullException("runtimeType");
            if (string.IsNullOrEmpty(fieldName)) throw new ArgumentException("Field name must be non-empty.", "fieldName");
            for (Type current = runtimeType; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            throw new MissingFieldException(runtimeType.FullName, fieldName);
        }

        internal static T Get<T>(object instance, string fieldName)
        {
            if (instance == null) throw new ArgumentNullException("instance");
            return (T)FindField(instance.GetType(), fieldName).GetValue(instance);
        }

        internal static void Set(object instance, string fieldName, object value)
        {
            if (instance == null) throw new ArgumentNullException("instance");
            FieldInfo field = FindField(instance.GetType(), fieldName);
            EnsureValueCompatible(field, value);
            field.SetValue(instance, value);
        }

        /// <summary>Resolves and validates both writes before either field is mutated; restores both original values if a write subsequently fails.</summary>
        internal static void SetPairTransactionally(object instance, string firstFieldName, object firstValue, string secondFieldName, object secondValue)
        {
            if (instance == null) throw new ArgumentNullException("instance");
            Type runtimeType = instance.GetType();
            FieldInfo first = FindField(runtimeType, firstFieldName);
            FieldInfo second = FindField(runtimeType, secondFieldName);
            if (first == second) throw new ArgumentException("Transactional fields must be distinct.");

            // All fallible metadata and value checks occur before the first mutation.
            EnsureValueCompatible(first, firstValue);
            EnsureValueCompatible(second, secondValue);
            object originalFirst = first.GetValue(instance);
            object originalSecond = second.GetValue(instance);

            try
            {
                first.SetValue(instance, firstValue);
                second.SetValue(instance, secondValue);
            }
            catch
            {
                // Attempt both rollbacks because a failing reflection setter may have performed a partial write.
                try { second.SetValue(instance, originalSecond); } catch { }
                try { first.SetValue(instance, originalFirst); } catch { }
                throw;
            }
        }

        private static void EnsureValueCompatible(FieldInfo field, object value)
        {
            Type fieldType = field.FieldType;
            if (value == null)
            {
                if (fieldType.IsValueType && Nullable.GetUnderlyingType(fieldType) == null)
                    throw new ArgumentException("Null cannot be assigned to value-type field " + field.Name + ".", "value");
                return;
            }
            if (!fieldType.IsInstanceOfType(value))
                throw new ArgumentException("Value type " + value.GetType().FullName + " is incompatible with field " + field.Name + " of type " + fieldType.FullName + ".", "value");
        }
    }
}
