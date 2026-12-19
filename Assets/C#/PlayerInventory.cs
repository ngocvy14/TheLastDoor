using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInventory : MonoBehaviour
{
    [Header("Keys")]
    [Tooltip("Đang giữ ít nhất một chìa khóa.")]
    public bool hasKey = false;

    [Tooltip("Danh sách các mã chìa khóa người chơi đang sở hữu.")]
    public List<string> keys = new List<string>();

    [Tooltip("Tiêu thụ (mất) chìa khóa sau khi mở khóa cửa. Nếu tắt, chìa khóa có thể dùng mãi mãi.")]
    public bool consumeKeyOnUse = false;

    public event System.Action<string> OnKeyCollected;
    public event System.Action<string> OnKeyUsed;

    /// <summary>
    /// Thêm chìa khóa vào túi đồ
    /// </summary>
    public void AddKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId)) keyId = "Key";

        if (!keys.Contains(keyId))
        {
            keys.Add(keyId);
        }
        hasKey = true;

        OnKeyCollected?.Invoke(keyId);
        Debug.Log($"[PlayerInventory] Đã nhặt chìa khóa: '{keyId}'");
    }

    public void RemoveKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId))
            return;

        keys.RemoveAll(storedKey =>
            string.Equals(storedKey, keyId, System.StringComparison.OrdinalIgnoreCase));
        hasKey = keys.Count > 0;
    }

    /// <summary>
    /// Kiểm tra người chơi có chìa khóa chỉ định không (hỗ trợ kiểm tra linh hoạt theo tên và tag keyitem)
    /// </summary>
    public bool HasKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId)) return hasKey;
        if (hasKey && keys.Count == 0) return true;
        if (keys.Contains(keyId)) return true;

        foreach (var k in keys)
        {
            if (string.Equals(k, keyId, System.StringComparison.OrdinalIgnoreCase)) return true;
            if (k.ToLower().Contains("key") && keyId.ToLower().Contains("key")) return true;
        }

        return false;
    }

    /// <summary>
    /// Kiểm tra đúng mã chìa khóa. Dùng cho cửa để tránh Clef, Key và các
    /// loại chìa khóa khác mở nhầm cửa của nhau.
    /// </summary>
    public bool HasExactKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId))
            return false;

        foreach (var storedKey in keys)
        {
            if (string.Equals(storedKey, keyId, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Hỗ trợ dữ liệu inventory cũ chỉ dùng hasKey cho chìa khóa Key.
        if (string.Equals(keyId, "Key", System.StringComparison.OrdinalIgnoreCase)
            && hasKey
            && keys.Count == 0)
        {
            return true;
        }

        return false;
    }

    public bool TryConsumeExactKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId))
            return false;

        for (int i = 0; i < keys.Count; i++)
        {
            if (!string.Equals(keys[i], keyId, System.StringComparison.OrdinalIgnoreCase))
                continue;

            string consumedKey = keys[i];
            keys.RemoveAt(i);
            hasKey = keys.Count > 0;
            OnKeyUsed?.Invoke(consumedKey);
            Debug.Log($"[PlayerInventory] Đã sử dụng chìa khóa: '{consumedKey}'");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Dùng chìa khóa
    /// </summary>
    public void UseKey(string keyId)
    {
        OnKeyUsed?.Invoke(keyId);

        if (!consumeKeyOnUse) return;

        if (keys.Contains(keyId))
        {
            keys.Remove(keyId);
        }

        if (keys.Count == 0)
        {
            hasKey = false;
        }

        Debug.Log($"[PlayerInventory] Đã sử dụng chìa khóa: '{keyId}'");
    }
}
