using System;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Доступ к приватным SerializeField-полям и методам GameController без изменения самого GameController.
/// Нужен, чтобы меню графики могло читать и менять настройки (renderScale, тени, VFX, частицы).
/// </summary>
public static class GameControllerReflection
{
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static FieldInfo Field(string fieldName)
    {
        return typeof(GameController).GetField(fieldName, InstanceFlags);
    }

    private static MethodInfo Method(string methodName)
    {
        return typeof(GameController).GetMethod(methodName, InstanceFlags, null, Type.EmptyTypes, null);
    }

    /// <summary>Ищет активный экземпляр GameController в сцене.</summary>
    public static GameController Find()
    {
        if (GameController.Instance != null) return GameController.Instance;
        return UnityEngine.Object.FindFirstObjectByType<GameController>();
    }

    public static bool GetBool(GameController controller, string fieldName, bool fallback = false)
    {
        if (controller == null) return fallback;

        FieldInfo field = Field(fieldName);
        if (field == null || field.FieldType != typeof(bool))
        {
            Debug.LogWarning($"[GameControllerReflection] Поле bool '{fieldName}' не найдено в GameController.");
            return fallback;
        }

        return (bool)field.GetValue(controller);
    }

    public static void SetBool(GameController controller, string fieldName, bool value)
    {
        if (controller == null) return;

        FieldInfo field = Field(fieldName);
        if (field == null || field.FieldType != typeof(bool))
        {
            Debug.LogWarning($"[GameControllerReflection] Поле bool '{fieldName}' не найдено в GameController.");
            return;
        }

        field.SetValue(controller, value);
    }

    public static float GetFloat(GameController controller, string fieldName, float fallback = 0f)
    {
        if (controller == null) return fallback;

        FieldInfo field = Field(fieldName);
        if (field == null || field.FieldType != typeof(float))
        {
            Debug.LogWarning($"[GameControllerReflection] Поле float '{fieldName}' не найдено в GameController.");
            return fallback;
        }

        return (float)field.GetValue(controller);
    }

    public static void SetFloat(GameController controller, string fieldName, float value)
    {
        if (controller == null) return;

        FieldInfo field = Field(fieldName);
        if (field == null || field.FieldType != typeof(float))
        {
            Debug.LogWarning($"[GameControllerReflection] Поле float '{fieldName}' не найдено в GameController.");
            return;
        }

        field.SetValue(controller, value);
    }

    /// <summary>Вызывает приватный метод без параметров, например ApplyVfxMode / ApplyShadowMode.</summary>
    public static void Invoke(GameController controller, string methodName)
    {
        if (controller == null) return;

        MethodInfo method = Method(methodName);
        if (method == null)
        {
            Debug.LogWarning($"[GameControllerReflection] Метод '{methodName}' не найден в GameController.");
            return;
        }

        method.Invoke(controller, null);
    }
}
