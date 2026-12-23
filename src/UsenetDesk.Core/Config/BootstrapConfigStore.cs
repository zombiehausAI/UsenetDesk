using System.Text.Json;
using System.Text.Json.Serialization;
using UsenetDesk.Core.Paths;

namespace UsenetDesk.Core.Config {
    /// <summary>Reads and writes config.json atomically, readable only by the user.</summary>
    public sealed class BootstrapConfigStore {
        private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        private static readonly JsonSerializerOptions Options = new() {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() },
        };

        private readonly UserFolder _folder;

        public BootstrapConfigStore(UserFolder folder) {
            _folder = folder;
        }

        /// <summary>Loads the config, or returns defaults if there is none yet. A damaged file raises an error that says how to recover.</summary>
        public BootstrapConfig Load() {
            if (!File.Exists(_folder.ConfigFile)) {
                return new BootstrapConfig();
            }

            try {
                var config = JsonSerializer.Deserialize<BootstrapConfig>(File.ReadAllText(_folder.ConfigFile), Options)
                    ?? throw new InvalidDataException("The file is empty.");
                if (config.SchemaVersion > BootstrapConfig.CurrentSchemaVersion) {
                    throw new InvalidDataException("It was written by a newer version of UsenetDesk. Update the app.");
                }

                config.DefaultRetention.Validate();
                return config;
            } catch (Exception ex) when (ex is JsonException or InvalidDataException or ArgumentOutOfRangeException) {
                throw new InvalidDataException($"Cannot read {_folder.ConfigFile}: {ex.Message} Fix or delete the file to start with default settings.", ex);
            }
        }

        public void Save(BootstrapConfig config) {
            _folder.EnsureCreated();
            var temp = _folder.ConfigFile + ".tmp";
            File.Delete(temp);
            using (var stream = new FileStream(temp, new FileStreamOptions {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                UnixCreateMode = PrivateFile,
            })) {
                JsonSerializer.Serialize(stream, config, Options);
            }

            File.Move(temp, _folder.ConfigFile, overwrite: true);
        }
    }
}
