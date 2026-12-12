using System;
using System.IO;
using System.Xml.Serialization;

namespace BedsideClock
{
    public sealed class Settings
    {
        private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(Settings));
        internal static readonly string DirectoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BedsideClock");
        private static readonly string FilePath = Path.Combine(DirectoryPath, "settings.xml");
        internal static readonly string ImportedAdhan = Path.Combine(DirectoryPath, "adhan.mp3");

        public bool Fajr = true;
        public bool ZuhrAsr = true;
        public bool MaghribIsha = true;
        public int FajrVolume = 35;
        public int ZuhrAsrVolume = 45;
        public int MaghribIshaVolume = 45;
        public int NightBrightness = 55;
        public int Morning = 6;
        public int Afternoon = 12;
        public int Evening = 17;
        public int Night = 21;
        public DisplayPreferences Display = new DisplayPreferences();
        public string LastFajr;
        public string LastZuhrAsr;
        public string LastMaghribIsha;

        internal static Settings Load(out string warning)
        {
            warning = null;
            if (!File.Exists(FilePath))
                return new Settings();
            try
            {
                using (var stream = File.OpenRead(FilePath))
                {
                    var settings = (Settings)Serializer.Deserialize(stream);
                    settings.Display = settings.Display ?? new DisplayPreferences();
                    if (settings.Morning < 1 || settings.Morning > 11 || settings.Afternoon < 11
                        || settings.Afternoon > 15 || settings.Afternoon <= settings.Morning
                        || settings.Evening <= settings.Afternoon || settings.Evening < 13
                        || settings.Night > 23 || settings.Evening >= settings.Night)
                        throw new InvalidDataException("Invalid day-part hours.");
                    return settings;
                }
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is InvalidDataException
                      || ex is UnauthorizedAccessException || ex is InvalidOperationException))
                    throw;
                warning = "Settings could not be read. Using defaults.";
                return new Settings();
            }
        }

        internal void Save()
        {
            Directory.CreateDirectory(DirectoryPath);
            string temporary = FilePath + ".tmp";
            using (var stream = File.Create(temporary))
                Serializer.Serialize(stream, this);
            if (File.Exists(FilePath))
                File.Replace(temporary, FilePath, null);
            else
                File.Move(temporary, FilePath);
        }

        internal Settings Copy()
        {
            return (Settings)MemberwiseClone();
        }

        internal string AudioPath
        {
            get
            {
                return File.Exists(ImportedAdhan) ? ImportedAdhan
                    : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "adhan.mp3");
            }
        }
    }
}
