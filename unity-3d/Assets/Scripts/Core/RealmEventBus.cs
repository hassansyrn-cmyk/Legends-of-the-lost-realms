using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public readonly struct ChapterLoadedEvent {
  public readonly int Chapter, Realm;
  public readonly float LoadSeconds;
  public ChapterLoadedEvent(int chapter, int realm, float loadSeconds) {
   Chapter = chapter; Realm = realm; LoadSeconds = loadSeconds;
  }
 }

 public readonly struct ChapterCompletedEvent {
  public readonly int Chapter, Stars, DifficultyTier;
  public readonly float Elapsed;
  public readonly bool NoHit, FullCollect;
  public ChapterCompletedEvent(int chapter, int stars, int difficultyTier, float elapsed, bool noHit, bool fullCollect) {
   Chapter = chapter; Stars = stars; DifficultyTier = difficultyTier;
   Elapsed = elapsed; NoHit = noHit; FullCollect = fullCollect;
  }
 }

 public readonly struct SaveSlotChangedEvent {
  public readonly int Slot;
  public SaveSlotChangedEvent(int slot) { Slot = slot; }
 }

 public readonly struct ConsentUpdatedEvent {
  public readonly int State;
  public ConsentUpdatedEvent(int state) { State = state; }
 }

 // Lightweight typed event bus decoupling Core, UI, Combat & Platform listeners.
 public static class RealmEventBus {
  static readonly Dictionary<Type, List<Delegate>> listeners = new Dictionary<Type, List<Delegate>>();

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  public static void Clear() => listeners.Clear();

  public static void Subscribe<T>(Action<T> handler) {
   if (handler == null) return;
   var type = typeof(T);
   if (!listeners.TryGetValue(type, out var list)) {
    list = new List<Delegate>(4);
    listeners[type] = list;
   }
   if (!list.Contains(handler)) list.Add(handler);
  }

  public static void Unsubscribe<T>(Action<T> handler) {
   if (handler == null) return;
   if (listeners.TryGetValue(typeof(T), out var list)) list.Remove(handler);
  }

  public static void Publish<T>(T evt) {
   if (!listeners.TryGetValue(typeof(T), out var list) || list.Count == 0) return;
   for (int i = list.Count - 1; i >= 0; i--) {
    if (i < list.Count && list[i] is Action<T> cb) cb(evt);
   }
  }
 }
}
