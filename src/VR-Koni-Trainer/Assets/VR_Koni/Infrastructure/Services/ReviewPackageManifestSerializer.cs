using System;
using System.IO;
using Newtonsoft.Json;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Newtonsoft-based implementation of <see cref="IReviewPackageManifestSerializer"/>.
    /// Keeps JSON serialization concerns inside the infrastructure layer.
    /// </summary>
    public class ReviewPackageManifestSerializer : IReviewPackageManifestSerializer
    {
        private static readonly JsonSerializerSettings settings = new()
        {
            Formatting = Formatting.Indented,
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            NullValueHandling = NullValueHandling.Ignore
        };

        public void Write(ReviewPackageManifest manifest, string filePath)
        {
            if (manifest == null)
                throw new ArgumentNullException(nameof(manifest));

            string json = JsonConvert.SerializeObject(manifest, settings);
            File.WriteAllText(filePath, json);
        }

        public bool TryRead(string filePath, out ReviewPackageManifest manifest)
        {
            manifest = null;

            try
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                    return false;

                string json = File.ReadAllText(filePath);
                manifest = JsonConvert.DeserializeObject<ReviewPackageManifest>(json, settings);
                return manifest != null;
            }
            catch (Exception)
            {
                manifest = null;
                return false;
            }
        }
    }
}
