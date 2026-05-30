using System;

namespace VR_Koni.Domain
{
    public class ReviewDataSource
    {
        public string Name { get; set; }
        public string FilePath { get; set; }
        public string RootPath { get; set; }
        public ReviewDataSourceType SourceType { get; set; }
        public string DeviceId { get; set; }
        public DateTime? UploadedAt { get; set; }
    }
    
}
