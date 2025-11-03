using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using FoodDiary;
using HtmlAgilityPack;
using SixLabors.ImageSharp;

internal class Program
{
    const string siteBase = @"C:\inetpub\nutrition.ozzard.org";

    private static void Main(string[] args)
    {
        DiaryReader reader = new();
        reader.LoadFrom(Path.Combine(siteBase, "raw"));

        // Bucket by day, sort forwards within each day.  Days start at 04:00.
        const int startOffsetHours = -4;
        SortedDictionary<DateOnly, SortedDictionary<DateTime, DiaryEntry>> buckets = [];
        foreach (DiaryEntry diaryEntry in reader.DiaryEntries)
        {
            DateOnly date = DateOnly.FromDateTime(diaryEntry.DateCreated.AddHours(startOffsetHours));
            if (!buckets.TryGetValue(date, out SortedDictionary<DateTime, DiaryEntry>? bucket))
            {
                bucket = [];
                buckets.Add(date, bucket);
            }
            bucket.Add(diaryEntry.DateCreated, diaryEntry);
        }

        HtmlDocument doc = new();
        string title = HttpUtility.HtmlEncode($"Rachel's food diary, compiled at {DateTime.Now:f}");
        doc.DocumentNode.AppendChild(HtmlNode.CreateNode($"""<!DOCTYPE html>"""));
        doc.DocumentNode.AppendChild(HtmlNode.CreateNode($"""<html lang="en"><head><title>{title}</title><link href="https://cdn.jsdelivr.net/npm/bootswatch@5.3.8/dist/slate/bootstrap.min.css" rel="stylesheet"></head><body><div class="container"><h1>{title}</h1></div></body></html>"""));
        HtmlNode container = doc.DocumentNode.SelectSingleNode("//body/div");
        foreach (DateOnly date in buckets.Keys.Reverse())
        {
            SortedDictionary<DateTime, DiaryEntry> bucket = buckets[date];
            container.AppendChild(HtmlNode.CreateNode($"<h2>{date:D}</h2>"));
            foreach (KeyValuePair<DateTime, DiaryEntry> entryPair in bucket)
            {
                DiaryEntry diaryEntry = entryPair.Value;
                string relativePath = Path.GetFileName(diaryEntry.ImagePath);
                string rawPath = $"raw/{relativePath}";
                string cookedPath = $"cooked/{Path.ChangeExtension(relativePath, ".webp")}";
                diaryEntry.Thumbnail.SaveAsWebp(Path.Combine(siteBase, cookedPath.Replace('/', Path.DirectorySeparatorChar)));
                container.AppendChild(HtmlNode.CreateNode($"""<p>{TimeOnly.FromDateTime(diaryEntry.DateCreated)} <a href="{rawPath}"><img src="{cookedPath}"></a></p>"""));
            }
        }
        doc.Save(Path.Combine(siteBase, "index.html"));
    }
}
