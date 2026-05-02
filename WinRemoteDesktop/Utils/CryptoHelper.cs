using System;
using System.Security.Cryptography;
using System.Text;

namespace WinRemoteDesktop.Utils;

public static class CryptoHelper
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WinRemoteDesktop_v2_Salt");

    public static string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return "";
        try
        {
            byte[] encrypted = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(plainText), Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }
        catch (Exception ex) { Logger.Error("密码加密失败", ex); return plainText; }
    }

    public static string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return "";
        try
        {
            byte[] plain = ProtectedData.Unprotect(
                Convert.FromBase64String(cipherText), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch { return cipherText; } // 旧版明文，直接返回
    }
}
