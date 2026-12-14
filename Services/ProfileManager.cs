using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using GostConnector.Models;

namespace GostConnector.Services
{
    public class ProfileStorageData
    {
        public string ActiveProfileId { get; set; }
        public List<GostProfile> Profiles { get; set; }

        public ProfileStorageData()
        {
            Profiles = new List<GostProfile>();
        }
    }

    public class ProfileManager
    {
        private readonly string _filePath;
        private readonly JavaScriptSerializer _serializer;

        public ProfileStorageData Data { get; private set; }

        public ProfileManager(string customPath = null)
        {
            if (string.IsNullOrEmpty(customPath))
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                _filePath = Path.Combine(dir, "profiles.json");
            }
            else
            {
                _filePath = customPath;
            }

            _serializer = new JavaScriptSerializer();
            Data = new ProfileStorageData();
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    string json = File.ReadAllText(_filePath);
                    Data = _serializer.Deserialize<ProfileStorageData>(json);
                }
            }
            catch
            {
                Data = null;
            }

            if (Data == null)
            {
                Data = new ProfileStorageData();
            }
            else if (Data.Profiles == null)
            {
                Data.Profiles = new List<GostProfile>();
            }
        }

        public void Save()
        {
            try
            {
                string json = _serializer.Serialize(Data);
                File.WriteAllText(_filePath, json);
            }
            catch
            {
                // 保存失败静默或记录
            }
        }

        public GostProfile GetActiveProfile()
        {
            if (Data.Profiles.Count == 0) return null;
            var found = Data.Profiles.Find(p => p.Id == Data.ActiveProfileId);
            return found ?? Data.Profiles[0];
        }
    }
}
