namespace VR_Koni.Core
{
    /// <summary>
    /// Single source of truth for the review-package upload artifact contract shared by the
    /// export/upload path and the import/download path.
    ///
    /// A review package is a ZIP archive with the following layout:
    ///
    ///   manifest.json
    ///   koni.sqlite
    ///   surgeries/
    ///     &lt;surgeryId&gt;/
    ///       cutout_right_*.png
    ///       cutout_front_*.png
    ///       cutout_top_*.png
    ///       cut_cervix_*.png
    ///
    /// The package contains, at minimum:
    /// - one SQLite database (<see cref="DEFAULT_DB_FILE_NAME"/>) used for operation/statistics
    ///   review, including the patient_settings rows needed to interpret each surgery's PatientId
    ///   and LLETZ min/max cut range;
    /// - a surgeries folder (<see cref="DEFAULT_SURGERIES_FOLDER_NAME"/>) preserving the live layout
    ///   surgeries/&lt;surgeryId&gt;/*.png for operation screenshots and other file-based assets;
    /// - a manifest (<see cref="MANIFEST_FILE_NAME"/>) with enough metadata to identify the device
    ///   and upload time. See ReviewPackageManifest for the manifest fields.
    ///
    /// Uploaded archives are named using <see cref="ReviewPackageFileName"/> so the listing flow can
    /// derive device id and upload time without downloading the archive first.
    ///
    /// Image paths are NOT rewritten on import. Screenshots are resolved relative to
    /// ReviewDataSource.RootPath, so different devices may reuse the same surgery ids without
    /// colliding.
    /// </summary>
    public static class ReviewPackageContract
    {
        /// <summary>Current manifest schema version written by the export path.</summary>
        public const int MANIFEST_SCHEMA_VERSION = 1;

        /// <summary>Relative file name of the manifest at the package root.</summary>
        public const string MANIFEST_FILE_NAME = "manifest.json";

        /// <summary>Default relative file name of the SQLite review database.</summary>
        public const string DEFAULT_DB_FILE_NAME = "koni.sqlite";

        /// <summary>Default relative folder name holding per-surgery assets.</summary>
        public const string DEFAULT_SURGERIES_FOLDER_NAME = "surgeries";
    }
}
