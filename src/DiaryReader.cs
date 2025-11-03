using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Processing;

namespace FoodDiary
{
    public class DiaryReader
    {
        const double LargestThumbnailDimension = 512.0; // Sneaky use of double to force double-length calculations later.
        const int DefaultDaysHistory = 21;

        public IList<DiaryEntry> DiaryEntries { get; } = [];

        public void LoadFrom(string path)
        {
            if (File.Exists(path) && ".jpg".Equals(Path.GetExtension(path)))
            {
                try
                {
                    Image original = Image.Load(path);

                    // Pull metadata, notably creation date.  Uses https://github.com/drewnoakes/metadata-extractor-dotnet - TODO: Does ImageSharp provide this?
                    if (original.Metadata.ExifProfile is not null && original.Metadata.ExifProfile.TryGetValue(ExifTag.DateTimeOriginal, out IExifValue<string>? dateTimeOriginal))
                    {
                        if (DateTime.TryParseExact(dateTimeOriginal.Value, "yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime parsedDateTimeOriginal))
                        {
                            Console.WriteLine(parsedDateTimeOriginal.ToString());

                            if (original.Metadata.ExifProfile.TryGetValue(ExifTag.UserComment, out IExifValue<EncodedString>? userComment))
                                Console.WriteLine(userComment.Value.ToString());

                            // Pull a small image suitable for most recognition jobs
                            double largestImageDimension = Math.Max(original.Width, original.Height);
                            double scaleFactor = LargestThumbnailDimension / largestImageDimension;
                            original.Mutate(x => x
                                .Resize((int)Math.Round(original.Width * scaleFactor), (int)Math.Round(original.Height * scaleFactor))
                            );
                            DiaryEntries.Add(new(path, original, parsedDateTimeOriginal));
                        }
                    }
                }
                catch (Exception ex)
                {
                    
                }
            }
            else if (System.IO.Directory.Exists(path))
            {
                foreach (string subPath in System.IO.Directory.EnumerateFileSystemEntries(path))
                    LoadFrom(subPath);
            }
            // else the path doesn't exist, so do nothing.
        }
    }

    public class DiaryEntry(string imagePath, Image thumbnail, DateTime dateCreated)
    {
        public string ImagePath { get; } = imagePath;
        public Image Thumbnail { get; } = thumbnail;
        public DateTime DateCreated { get; } = dateCreated;
    }
}
