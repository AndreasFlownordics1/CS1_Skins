using System;
using ColossalFramework;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Loads and saves the Network Skins keys. Writes only after a full read.</summary>
    public class CityData : SerializableDataExtensionBase
    {
        private static ISerializableData _city;
        private static bool _pending;
        private static byte[] _current, _legacy, _active;

        public override void OnCreated(ISerializableData serializableData)
        {
            base.OnCreated(serializableData);
            _city = serializableData;
            _pending = false;
            _current = null;
            _legacy = null;
            _active = null;
        }

        public static void LoadPending()
        {
            if (!_pending || Controller.Waiting || !Manager.Ready) return;
            _pending = false;
            Read(_current, _legacy, _active);
        }

        public override void OnLoadData()
        {
            base.OnLoadData();
            if (Controller.Waiting) return;
            try
            {
                byte[] current = _city != null ? _city.LoadData(Record.CurrentKey) : null;
                byte[] legacy = _city != null ? _city.LoadData(Record.LegacyKey) : null;
                byte[] active = _city != null ? _city.LoadData(Manager.ActiveKey) : null;
                if (!Manager.Ready)
                {
                    _pending = true;
                    _current = current;
                    _legacy = legacy;
                    _active = active;
                    return;
                }
                Read(current, legacy, active);
            }
            catch (Exception e)
            {
                Manager.Held = true;
                Manager.CanWrite = false;
                Mod.Fail("The skins could not be loaded.", e);
                Show(Text.ReadFailed);
            }
        }

        private static void Read(byte[] current, byte[] legacy, byte[] active)
        {
            try
            {
                Manager.Load(current, legacy);
                if (!Manager.Held) Manager.LoadActive(active);
                if (Manager.Held) Show(Text.ReadFailed + "\n\n" + Manager.LoadError);
                else
                {
                    System.Collections.Generic.List<string> missing = Manager.Missing();
                    if (missing.Count > 0) Show(Text.Missing + "\n\n" + string.Join("\n", missing.ToArray()));
                }
            }
            catch (Exception e)
            {
                Manager.Held = true;
                Manager.CanWrite = false;
                Mod.Fail("The skins could not be loaded.", e);
                Show(Text.ReadFailed);
            }
        }

        public override void OnSaveData()
        {
            base.OnSaveData();
            if (_city == null || Controller.Waiting || !Manager.CanWrite) return;
            try
            {
                byte[] data = Manager.Save();
                if (data == null) return;
                if (data.Length == 0) _city.EraseData(Record.CurrentKey);
                else _city.SaveData(Record.CurrentKey, data);
                byte[] active = Manager.SaveActive();
                if (active == null || active.Length == 0) _city.EraseData(Manager.ActiveKey);
                else _city.SaveData(Manager.ActiveKey, active);
            }
            catch (Exception e) { Mod.Fail("The skins could not be saved.", e); }
        }

        public override void OnReleased()
        {
            _city = null;
            base.OnReleased();
        }

        private static void Show(string text)
        {
            try
            {
                ExceptionPanel panel = UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel");
                panel.SetMessage(Text.Name, text, false);
            }
            catch (Exception e) { Mod.Log(text + " " + e.Message); }
        }
    }
}
