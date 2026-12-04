using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LostRealms {
 // Dual-slot atomic file save store with SHA-256 tamper protection, backup recovery & 3 save slots.
 public static class AtomicSaveStore {
  public const int SlotCount = 3;
  const string ActiveSlotKey = "LostRealms3D.ActiveSlot";

  public static string CustomRootDirectory;

  [Serializable]
  public sealed class SaveEnvelope {
   public int version = 1;
   public int slot;
   public long timestampUtc;
   public string sha256;
   public string payload;
  }

  public struct SlotSummary {
   public int Slot;
   public bool Exists, Corrupted;
   public long TimestampUtc;
   public int Bytes;
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { CustomRootDirectory = null; }

  public static string RootDirectory =>
   !string.IsNullOrEmpty(CustomRootDirectory)
    ? CustomRootDirectory
    : Path.Combine(Application.persistentDataPath, "Saves");

  public static int ActiveSlot {
   get => Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey, 0), 0, SlotCount - 1);
   set {
    PlayerPrefs.SetInt(ActiveSlotKey, Mathf.Clamp(value, 0, SlotCount - 1));
    PlayerPrefs.Save();
   }
  }

  public static string PrimaryPath(int slot) => Path.Combine(RootDirectory, $"save_slot{Mathf.Clamp(slot, 0, SlotCount - 1)}_a.json");
  public static string BackupPath(int slot) => Path.Combine(RootDirectory, $"save_slot{Mathf.Clamp(slot, 0, SlotCount - 1)}_b.json");

  public static string ComputeSha256(string text) {
   using var sha = SHA256.Create();
   byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
   var sb = new StringBuilder(64);
   for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
   return sb.ToString();
  }

  public static bool VerifyEnvelope(string envelopeJson, out string payload, out SaveEnvelope env) {
   payload = null;
   env = null;
   if (string.IsNullOrEmpty(envelopeJson)) return false;
   try {
    env = JsonUtility.FromJson<SaveEnvelope>(envelopeJson);
    if (env == null || string.IsNullOrEmpty(env.payload) || string.IsNullOrEmpty(env.sha256)) return false;
    string expected = ComputeSha256(env.payload);
    if (!string.Equals(expected, env.sha256, StringComparison.OrdinalIgnoreCase)) return false;
    payload = env.payload;
    return true;
   } catch {
    return false;
   }
  }

  public static bool TryLoad(int slot, out string payload, out bool recoveredFromBackup) {
   slot = Mathf.Clamp(slot, 0, SlotCount - 1);
   recoveredFromBackup = false;
   payload = null;

   string primary = PrimaryPath(slot);
   if (File.Exists(primary)) {
    try {
     string raw = File.ReadAllText(primary, Encoding.UTF8);
     if (VerifyEnvelope(raw, out payload, out _)) return true;
    } catch { }
   }

   string backup = BackupPath(slot);
   if (File.Exists(backup)) {
    try {
     string rawB = File.ReadAllText(backup, Encoding.UTF8);
     if (VerifyEnvelope(rawB, out payload, out _)) {
      recoveredFromBackup = true;
      WriteAtomicRaw(primary, rawB);
      return true;
     }
    } catch { }
   }

   return false;
  }

  public static bool Save(int slot, string payload) {
   if (string.IsNullOrEmpty(payload)) return false;
   slot = Mathf.Clamp(slot, 0, SlotCount - 1);
   Directory.CreateDirectory(RootDirectory);

   string primary = PrimaryPath(slot);
   string backup = BackupPath(slot);

   // Promote last verified primary to backup slot before replacing primary.
   if (File.Exists(primary)) {
    try {
     string prev = File.ReadAllText(primary, Encoding.UTF8);
     if (VerifyEnvelope(prev, out _, out _)) WriteAtomicRaw(backup, prev);
    } catch { }
   }

   var env = new SaveEnvelope {
    version = 1,
    slot = slot,
    timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    sha256 = ComputeSha256(payload),
    payload = payload
   };
   string envelopeJson = JsonUtility.ToJson(env);
   bool ok = WriteAtomicRaw(primary, envelopeJson);
   if (ok && !File.Exists(backup)) WriteAtomicRaw(backup, envelopeJson);
   return ok;
  }

  public static SlotSummary GetSlotSummary(int slot) {
   slot = Mathf.Clamp(slot, 0, SlotCount - 1);
   var summary = new SlotSummary { Slot = slot };
   string primary = PrimaryPath(slot);
   string backup = BackupPath(slot);
   if (!File.Exists(primary) && !File.Exists(backup)) return summary;

   summary.Exists = true;
   if (File.Exists(primary)) {
    try {
     string raw = File.ReadAllText(primary, Encoding.UTF8);
     if (VerifyEnvelope(raw, out string payload, out var env)) {
      summary.TimestampUtc = env.timestampUtc;
      summary.Bytes = payload.Length;
      return summary;
     }
    } catch { }
   }
   if (File.Exists(backup)) {
    try {
     string rawB = File.ReadAllText(backup, Encoding.UTF8);
     if (VerifyEnvelope(rawB, out string payload, out var env)) {
      summary.TimestampUtc = env.timestampUtc;
      summary.Bytes = payload.Length;
      return summary;
     }
    } catch { }
   }
   summary.Corrupted = true;
   return summary;
  }

  public static void DeleteSlot(int slot) {
   slot = Mathf.Clamp(slot, 0, SlotCount - 1);
   try { if (File.Exists(PrimaryPath(slot))) File.Delete(PrimaryPath(slot)); } catch { }
   try { if (File.Exists(BackupPath(slot))) File.Delete(BackupPath(slot)); } catch { }
  }

  static bool WriteAtomicRaw(string path, string content) {
   try {
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    string tmp = path + ".tmp";
    File.WriteAllText(tmp, content, Encoding.UTF8);
    if (File.Exists(path)) {
     File.Copy(tmp, path, true);
     File.Delete(tmp);
    } else {
     File.Move(tmp, path);
    }
    return true;
   } catch (Exception e) {
    Debug.LogWarning("ATOMIC_SAVE_WRITE_FAILED " + e.Message);
    return false;
   }
  }
 }
}
