namespace VR_Koni.Domain
{
    public class ReviewDataSource
    {
        string Name { get; set; }
        string FilePath { get; set; }
        string RootPath { get; set; }
        ReviewDataSourceType SourceType { get; set; }
        string DeviceId { get; set; }
        string UploadedAt { get; set; }
    }
    
}
