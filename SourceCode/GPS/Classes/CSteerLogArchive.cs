using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace AgOpenGPS
{
    /// <summary>
    /// Keeps the files of the steer log small: the csv files of a log go into one zip, and the oldest
    /// zips are deleted when the folder is too large. Only files of the steer log are ever touched.
    ///
    /// Slow, not to be used on the thread of the steering. Nothing here throws, the answer is a line for the event log.
    /// </summary>
    public static class CSteerLogArchive
    {
        public const long MostBytes = 1024L * 1024 * 1024;

        private const string Prefix = "Steer_";
        private const int longestField = 60;
        private static readonly string[] endings = { CSteerLog.CyclesEnding, CSteerLog.SettingsEnding, CSteerLog.TurnsEnding };

        /// <summary>
        /// Name for a new log, Steer_field_date_time. Never one that is in use
        /// </summary>
        /// <param name="field">empty when no field is open</param>
        public static string NewName(string directory, string field, DateTime now)
        {
            string name = Prefix;
            field = new string((field ?? "").Where(c => !Path.GetInvalidFileNameChars().Contains(c)).Take(longestField).ToArray()).Trim();
            if (field != "") name += field + "_";
            name += now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);

            string free = name;
            for (int i = 2; IsUsed(directory, free); i++) free = name + "_" + i;
            return free;
        }

        private static bool IsUsed(string directory, string name)
        {
            string path = Path.Combine(directory, name);
            return File.Exists(path + ".zip") || endings.Any(ending => File.Exists(path + ending));
        }

        /// <summary>
        /// Put the files of this log into name.zip. They are deleted only when the zip is complete and on the disk
        /// </summary>
        /// <returns>what happened</returns>
        public static string Zip(string directory, string name)
        {
            string path = Path.Combine(directory, name);
            string zip = path + ".zip", part = zip + ".part";
            try
            {
                string[] files = endings.Select(ending => path + ending).Where(File.Exists).ToArray();
                if (files.Length == 0) return "";

                //the name changes to .zip only at the end, so with a zip only the deleting was interrupted
                if (!File.Exists(zip))
                {
                    DateTime written = files.Max(file => File.GetLastWriteTimeUtc(file));
                    using (FileStream stream = new FileStream(part, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    {
                        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
                        {
                            foreach (string file in files)
                            {
                                //fails when the file is still being written, by this or another program
                                using (FileStream from = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                                using (Stream to = archive.CreateEntry(Path.GetFileName(file), CompressionLevel.Optimal).Open())
                                    from.CopyTo(to);
                            }
                        }
                        stream.Flush(true);
                    }
                    //the age of the log, not of the zip
                    File.SetLastWriteTimeUtc(part, written);
                    File.Move(part, zip);
                }

                foreach (string file in files) File.Delete(file);
                return "Steer log zipped: " + zip;
            }
            catch (Exception ex)
            {
                //the csv files are still there, they are tried again at the next start
                try { File.Delete(part); } catch { }
                return "Steer log not zipped: " + name + ", " + ex.Message;
            }
        }

        /// <summary>
        /// Zip what was left behind when the program or the power stopped
        /// </summary>
        public static string ZipLeftovers(string directory)
        {
            try
            {
                List<string> names = new List<string>();
                foreach (string ending in endings)
                {
                    foreach (string file in Directory.GetFiles(directory, Prefix + "*" + ending))
                        names.Add(Path.GetFileName(file).Substring(0, Path.GetFileName(file).Length - ending.Length));
                }
                return string.Join("\r", names.Distinct().Select(name => Zip(directory, name)).Where(text => text != ""));
            }
            catch (Exception ex)
            {
                return "Steer log, leftovers: " + ex.Message;
            }
        }

        /// <summary>
        /// Delete the oldest zips of the steer log until the whole folder is not larger than this
        /// </summary>
        public static string Limit(string directory, long mostBytes)
        {
            int count = 0;
            try
            {
                DirectoryInfo folder = new DirectoryInfo(directory);
                long size = folder.GetFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);
                if (size <= mostBytes) return "";

                foreach (FileInfo file in folder.GetFiles(Prefix + "*.zip")
                    .Where(file => file.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(file => file.LastWriteTimeUtc).ToArray())
                {
                    if (size <= mostBytes) break;

                    long length = file.Length;
                    try { file.Delete(); }
                    catch (IOException) { continue; }
                    catch (UnauthorizedAccessException) { continue; }
                    size -= length;
                    count++;
                }
                return "Steer log, old zips deleted: " + count + ", folder is now " + (size / 1024 / 1024) + " MB";
            }
            catch (Exception ex)
            {
                return "Steer log, old zips: " + ex.Message;
            }
        }
    }
}
