using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

namespace AgOpenGPS
{
    /// <summary>
    /// Detailed log of the steering: one line for every GPS cycle, all settings at the start, and every change after that.
    /// Two csv files are made each time it is started, name_cycles.csv and name_settings.csv.
    /// The lines are written to the disk by a thread of its own, so a slow disk can not hold up the steering.
    ///
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CSteerLog
    {
        /// <summary>
        /// Never written: secrets, and the place of the simulator. A log is made to be given to others
        /// </summary>
        private static readonly string[] neverLogged = { "ApiKey", "Password", "SimLatitude", "SimLongitude" };

        public const string CyclesEnding = "_cycles.csv", SettingsEnding = "_settings.csv";

        private const int mostWaiting = 5000;

        private class Line
        {
            public bool isSetting;
            public string text;
        }

        private class Setting
        {
            public string group;
            public string name;
            public Func<object> read;
            public object last;
        }

        private readonly string[] columns;
        private readonly List<Setting> settings = new List<Setting>();
        private readonly StringBuilder row = new StringBuilder(512);
        private readonly Stopwatch clock = new Stopwatch();

        private BlockingCollection<Line> waiting;
        private Thread writer;
        private string cyclesFile = "", settingsFile = "";
        private double lastCheck = 0;
        private volatile string problem = "";

        public bool IsOn { get; private set; } = false;

        /// <summary>
        /// Empty when all is well. The disk is full, or the file can not be written
        /// </summary>
        public string Problem => problem;

        /// <summary>
        /// Lines that were lost because the disk was too slow
        /// </summary>
        public int Lost { get; private set; } = 0;

        public string CyclesFile => cyclesFile;
        public string SettingsFile => settingsFile;

        /// <param name="columns">names of the values that are added for every cycle</param>
        public CSteerLog(params string[] columns)
        {
            this.columns = columns;
        }

        /// <summary>
        /// One value to watch
        /// </summary>
        public void Watch(string group, string name, Func<object> read)
        {
            settings.Add(new Setting { group = group, name = name, read = read });
        }

        /// <summary>
        /// All public fields of a settings class. It is asked for again every time, loading a profile can make a new one
        /// </summary>
        public void WatchAll(string group, Type type, Func<object> owner)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (IsNeverLogged(field.Name)) continue;

                FieldInfo here = field;
                Type kind = field.FieldType;
                if (kind.IsValueType || kind == typeof(string))
                {
                    Watch(group, field.Name, () => here.GetValue(owner()));
                    continue;
                }

                //a class in the settings, its own values
                foreach (PropertyInfo property in kind.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (!property.CanRead || property.GetIndexParameters().Length > 0 || IsNeverLogged(property.Name)) continue;

                    PropertyInfo inside = property;
                    Watch(group, field.Name + "." + property.Name, () =>
                    {
                        object holder = here.GetValue(owner());
                        return holder == null ? null : inside.GetValue(holder, null);
                    });
                }
            }
        }

        private static bool IsNeverLogged(string name)
        {
            foreach (string part in neverLogged)
            {
                if (name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// Begin new files and write all settings as they are now
        /// </summary>
        /// <param name="name">of the files, without extension</param>
        public void Start(string directory, string name, string version)
        {
            if (IsOn) return;

            problem = "";
            Lost = 0;
            row.Clear();
            cyclesFile = Path.Combine(directory, name + CyclesEnding);
            settingsFile = Path.Combine(directory, name + SettingsEnding);
            waiting = new BlockingCollection<Line>(mostWaiting);
            IsOn = true;
            lastCheck = 0;
            clock.Restart();

            Put(false, "time_utc,t_s," + string.Join(",", columns));
            Put(true, "time_utc,t_s,what,group,name,old,new");
            Put(true, Now() + ",start,Program,Version,," + Quote(version));
            foreach (Setting setting in settings)
            {
                setting.last = Read(setting);
                Put(true, Now() + ",start," + setting.group + "," + setting.name + ",," + Quote(ToText(setting.last)));
            }

            BlockingCollection<Line> lines = waiting;
            string cycles = cyclesFile, changes = settingsFile;
            writer = new Thread(() => Write(lines, cycles, changes))
            {
                IsBackground = true,
                Name = "Steer log",
                Priority = ThreadPriority.BelowNormal
            };
            writer.Start();
        }

        /// <summary>
        /// Write what is still waiting and close the files
        /// </summary>
        public void Stop()
        {
            Finish()?.Join(3000);
        }

        /// <summary>
        /// The same without waiting for the disk
        /// </summary>
        /// <returns>the files are closed when this thread ends, null when the log is not on</returns>
        public Thread Finish()
        {
            if (!IsOn) return null;

            CheckSettings();
            IsOn = false;
            waiting.CompleteAdding();
            clock.Stop();
            return writer;
        }

        #region One cycle, the values in the order of the columns

        public void Add(double value, int decimals)
        {
            row.Append(',');
            if (double.IsNaN(value) || double.IsInfinity(value)) return;
            row.Append(Math.Round(value, decimals).ToString(CultureInfo.InvariantCulture));
        }

        public void Add(int value)
        {
            row.Append(',').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public void Add(bool value)
        {
            row.Append(value ? ",1" : ",0");
        }

        /// <summary>
        /// This value is not there now
        /// </summary>
        public void AddNothing()
        {
            row.Append(',');
        }

        public void EndCycle()
        {
            if (!IsOn) return;

            Put(false, Now() + row);
            row.Clear();

            if (clock.Elapsed.TotalSeconds - lastCheck < 0.5) return;
            lastCheck = clock.Elapsed.TotalSeconds;
            CheckSettings();
        }

        #endregion

        /// <summary>
        /// Write the settings that are not the same as last time
        /// </summary>
        public void CheckSettings()
        {
            if (!IsOn) return;

            foreach (Setting setting in settings)
            {
                object value = Read(setting);
                if (Equals(value, setting.last)) continue;

                Put(true, Now() + ",change," + setting.group + "," + setting.name + ","
                    + Quote(ToText(setting.last)) + "," + Quote(ToText(value)));
                setting.last = value;
            }
        }

        private static object Read(Setting setting)
        {
            try
            {
                return setting.read();
            }
            catch (Exception ex)
            {
                return "? " + ex.GetType().Name;
            }
        }

        private void Put(bool isSetting, string text)
        {
            if (!waiting.TryAdd(new Line { isSetting = isSetting, text = text })) Lost++;
        }

        private string Now()
        {
            return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                + "," + clock.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string ToText(object value)
        {
            if (value == null) return "";
            if (value is IFormattable number) return number.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private static string Quote(string text)
        {
            if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        //on the thread of the log
        private void Write(BlockingCollection<Line> lines, string cycles, string changes)
        {
            try
            {
                using (StreamWriter cycleWriter = new StreamWriter(cycles, false, new UTF8Encoding(false)))
                using (StreamWriter settingWriter = new StreamWriter(changes, false, new UTF8Encoding(false)))
                {
                    Stopwatch sinceFlush = Stopwatch.StartNew();
                    while (!lines.IsCompleted)
                    {
                        if (lines.TryTake(out Line line, 500)) (line.isSetting ? settingWriter : cycleWriter).WriteLine(line.text);

                        //not more than about a second is lost when the power goes off
                        if (sinceFlush.ElapsedMilliseconds < 1000) continue;
                        cycleWriter.Flush();
                        settingWriter.Flush();
                        sinceFlush.Restart();
                    }
                }
            }
            catch (Exception ex)
            {
                //not when a new log has begun since
                if (cycles == cyclesFile) problem = ex.Message;
            }
        }
    }
}
