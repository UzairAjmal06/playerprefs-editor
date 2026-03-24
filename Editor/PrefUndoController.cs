using System.Collections.Generic;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Owns undo/redo stacks and applies operation records symmetrically.
    /// Every record is self-contained: applying it with isRedo=false undoes, isRedo=true redoes.
    /// </summary>
    internal class PrefUndoController
    {
        private readonly Stack<UndoRecord> _undoStack = new Stack<UndoRecord>();
        private readonly Stack<UndoRecord> _redoStack = new Stack<UndoRecord>();
        private readonly PrefStore         _store;

        public int UndoCount => _undoStack.Count;
        public int RedoCount => _redoStack.Count;

        public event System.Action<string> OnStatusChanged;

        public PrefUndoController(PrefStore store)
        {
            _store = store;
        }

        /// <summary>Pushes a new undo record and clears the redo stack.</summary>
        public void Push(UndoRecord record)
        {
            _undoStack.Push(record);
            _redoStack.Clear();
        }

        /// <summary>Reverses the most recent operation. Returns false if nothing to undo.</summary>
        public bool Undo()
        {
            if (_undoStack.Count == 0) return false;
            var r = _undoStack.Pop();
            Apply(r, isRedo: false);
            _redoStack.Push(r);
            return true;
        }

        /// <summary>Re-applies the most recently undone operation. Returns false if nothing to redo.</summary>
        public bool Redo()
        {
            if (_redoStack.Count == 0) return false;
            var r = _redoStack.Pop();
            Apply(r, isRedo: true);
            _undoStack.Push(r);
            return true;
        }

        private void Apply(UndoRecord r, bool isRedo)
        {
            switch (r.Action)
            {
                case UndoRecord.Op.Set:
                {
                    string   targetVal  = isRedo ? r.NewRawValue : r.OldRawValue;
                    PrefType targetType = isRedo ? r.NewType     : r.OldType;
                    var existing        = _store.Find(r.Key);
                    if (targetVal == null)
                    {
                        PlayerPrefs.DeleteKey(r.Key);
                        if (existing != null) _store.Remove(existing);
                    }
                    else
                    {
                        PrefPlatformLoader.ApplyPrefWrite(r.Key, targetVal, targetType);
                        if (existing != null)
                        {
                            existing.RawValue = targetVal;
                            existing.Type     = targetType;
                            existing.IsDirty  = false;
                            existing.IsValid  = true;
                        }
                        else
                            _store.Add(new PrefEntry { Key = r.Key, RawValue = targetVal, Type = targetType });
                    }
                    PlayerPrefs.Save();
                    break;
                }

                case UndoRecord.Op.Add:
                    if (isRedo)
                    {
                        PrefPlatformLoader.ApplyPrefWrite(r.Key, r.NewRawValue, r.NewType);
                        _store.Add(new PrefEntry { Key = r.Key, RawValue = r.NewRawValue, Type = r.NewType });
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey(r.Key);
                        _store.RemoveKey(r.Key);
                    }
                    PlayerPrefs.Save();
                    break;

                case UndoRecord.Op.Delete:
                    if (isRedo)
                    {
                        PlayerPrefs.DeleteKey(r.Key);
                        _store.RemoveKey(r.Key);
                    }
                    else
                    {
                        PrefPlatformLoader.ApplyPrefWrite(r.Key, r.OldRawValue, r.OldType);
                        _store.Add(new PrefEntry { Key = r.Key, RawValue = r.OldRawValue, Type = r.OldType });
                    }
                    PlayerPrefs.Save();
                    break;

                case UndoRecord.Op.BulkDelete:
                    if (isRedo)
                    {
                        foreach (var (k, _, _) in r.Bulk)
                        { PlayerPrefs.DeleteKey(k); _store.RemoveKey(k); }
                    }
                    else
                    {
                        foreach (var (k, v, t) in r.Bulk)
                        {
                            PrefPlatformLoader.ApplyPrefWrite(k, v, t);
                            _store.Add(new PrefEntry { Key = k, RawValue = v, Type = t });
                        }
                    }
                    PlayerPrefs.Save();
                    break;

                case UndoRecord.Op.Rename:
                {
                    string fromKey = isRedo ? r.OldKey : r.Key;
                    string toKey   = isRedo ? r.Key    : r.OldKey;
                    PrefPlatformLoader.ApplyPrefWrite(toKey, r.OldRawValue, r.OldType);
                    PlayerPrefs.DeleteKey(fromKey);
                    PlayerPrefs.Save();
                    var existing = _store.Find(fromKey);
                    if (existing != null)
                    {
                        existing.Key = toKey;
                        _store.UpdateKey(existing, fromKey);
                    }
                    else
                        _store.Add(new PrefEntry { Key = toKey, RawValue = r.OldRawValue, Type = r.OldType });
                    break;
                }

                case UndoRecord.Op.BulkSet:
                    foreach (var (k, oldRaw, oldType, newRaw, newType) in r.BulkSet)
                    {
                        string   targetRaw  = isRedo ? newRaw  : oldRaw;
                        PrefType targetType = isRedo ? newType : oldType;
                        var existing = _store.Find(k);
                        if (targetRaw == null)
                        {
                            PlayerPrefs.DeleteKey(k);
                            if (existing != null) _store.Remove(existing);
                        }
                        else
                        {
                            PrefPlatformLoader.ApplyPrefWrite(k, targetRaw, targetType);
                            if (existing != null)
                            {
                                existing.RawValue = targetRaw;
                                existing.Type     = targetType;
                                existing.IsDirty  = false;
                                existing.IsValid  = true;
                            }
                            else
                                _store.Add(new PrefEntry { Key = k, RawValue = targetRaw, Type = targetType });
                        }
                    }
                    PlayerPrefs.Save();
                    break;
            }

            OnStatusChanged?.Invoke(isRedo ? "Redo applied." : "Undo applied.");
        }
    }
}
