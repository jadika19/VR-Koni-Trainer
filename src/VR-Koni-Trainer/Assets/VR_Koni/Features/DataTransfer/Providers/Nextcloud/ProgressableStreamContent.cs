using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// HttpContent wrapper that reports upload progress.
    /// </summary>
    internal class ProgressableStreamContent : HttpContent
    {
        private const float PROGRESS_REPORT_STEP = 0.05f;
        private const int BUFFER_SIZE = 8192;

        private readonly byte[] content;
        private readonly IProgress<float> progress;

        public ProgressableStreamContent(byte[] content, IProgress<float> progress)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.progress = progress;
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
        {
            using MemoryStream memoryStream = new(content);
            byte[] buffer = new byte[BUFFER_SIZE];
            long totalBytes = content.Length;
            long bytesUploaded = 0;
            float lastReportedProgress = 0f;
            int bytesRead;

            while ((bytesRead = await memoryStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                await stream.WriteAsync(buffer, 0, bytesRead);
                bytesUploaded += bytesRead;

                float currentProgress = (float)bytesUploaded / totalBytes;
                if (currentProgress - lastReportedProgress < PROGRESS_REPORT_STEP && currentProgress < 1f)
                    continue;

                lastReportedProgress = currentProgress;
                progress?.Report(currentProgress);
            }
        }

        protected override bool TryComputeLength(out long length)
        {
            length = content.Length;
            return true;
        }
    }
}
