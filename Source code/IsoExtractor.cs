using System;
using System.IO;
using DiscUtils;
using DiscUtils.Iso9660;
using DiscUtils.Udf;

namespace InFinityRAPIDBURNER
{
    public static class IsoExtractor
    {
        public static void ExtractToFolder(string isoFilePath, string targetRootPath, IProgress<double> progress)
        {
            DiscUtils.OpticalDisk.Formats.Register();

            using (FileStream isoStream = File.OpenRead(isoFilePath))
            {
                DiscFileSystem reader;
                if (UdfReader.Detect(isoStream))
                {
                    reader = new UdfReader(isoStream);
                }
                else
                {
                    reader = new CDReader(isoStream, true);
                }

                using (reader)
                {
                    long totalBytes = GetTotalDiscBytes(reader.Root);
                    long copiedBytes = 0;
                    CopyDiscDirectory(reader.Root, targetRootPath, totalBytes, ref copiedBytes, progress);
                }
            }
        }

        private static long GetTotalDiscBytes(DiscDirectoryInfo dir)
        {
            long total = 0;

            foreach (DiscFileInfo file in dir.GetFiles())
            {
                total += file.Length;
            }

            foreach (DiscDirectoryInfo subDir in dir.GetDirectories())
            {
                total += GetTotalDiscBytes(subDir);
            }

            return total;
        }

        private static void CopyDiscDirectory(
            DiscDirectoryInfo sourceDir,
            string targetDir,
            long totalBytes,
            ref long copiedBytes,
            IProgress<double> progress)
        {
            Directory.CreateDirectory(targetDir);
            byte[] buffer = new byte[81920];

            foreach (DiscFileInfo file in sourceDir.GetFiles())
            {
                string cleanName = file.Name.Split(';')[0];
                string destFile = Path.Combine(targetDir, cleanName);

                using (Stream sourceStream = file.OpenRead())
                using (FileStream destStream = File.Create(destFile))
                {
                    int bytesRead;
                    while ((bytesRead = sourceStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        destStream.Write(buffer, 0, bytesRead);
                        copiedBytes += bytesRead;

                        if (totalBytes > 0)
                        {
                            progress?.Report((double)copiedBytes / totalBytes * 100.0);
                        }
                    }
                }
            }

            foreach (DiscDirectoryInfo subDir in sourceDir.GetDirectories())
            {
                string destSubDir = Path.Combine(targetDir, subDir.Name);
                CopyDiscDirectory(subDir, destSubDir, totalBytes, ref copiedBytes, progress);
            }
        }
    }
}