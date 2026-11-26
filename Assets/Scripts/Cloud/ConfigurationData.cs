using System;

namespace BlockClash.Cloud
{
    [Serializable]
    public class ConfigurationData
    {
        public float sfxVolume = 1.0f;
        public bool sfxMuted = false;

        public ConfigurationData()
        {
            sfxVolume = 1.0f;
            sfxMuted = false;
        }
    }
}
