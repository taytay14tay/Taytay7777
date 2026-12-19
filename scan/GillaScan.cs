using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MelonLoader;

[assembly: MelonInfo(typeof(GillaScan.Scan), "GillaScan", "1.0.0", "you")]
[assembly: MelonGame(null, null)]

namespace GillaScan
{
    // Разведка: ничего не меняет в игре. Через 40 секунд после старта
    // записывает список классов игры в текстовый файл.
    public class Scan : MelonMod
    {
        private DateTime start;
        private bool done;

        private static readonly string[] Keys =
        {
            "player", "locomotion", "movement", "controller", "photon", "fusion",
            "network", "room", "lobby", "rig", "hand", "jump", "speed", "tag"
        };

        public override void OnInitializeMelon()
        {
            start = DateTime.UtcNow;
            LoggerInstance.Msg("GillaScan loaded");
        }

        public override void OnUpdate()
        {
            if (done || (DateTime.UtcNow - start).TotalSeconds < 40) return;
            done = true;
            try { Dump(); }
            catch (Exception e) { LoggerInstance.Error("Dump failed: " + e); }
        }

        private void Dump()
        {
            var sb = new StringBuilder();
            var asms = AppDomain.CurrentDomain.GetAssemblies();

            sb.AppendLine("== ASSEMBLIES ==");
            foreach (var a in asms.OrderBy(x => x.GetName().Name))
                sb.AppendLine(a.GetName().Name);

            sb.AppendLine();
            sb.AppendLine("== TYPES (по ключевым словам) ==");
            int lines = 0;
            foreach (var a in asms)
            {
                string an = a.GetName().Name;
                bool gameAsm = an.Contains("Assembly-CSharp") || an.Contains("Photon") || an.Contains("Fusion");
                if (!gameAsm) continue;

                Type[] types;
                try { types = a.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }

                foreach (var t in types)
                {
                    string n = t.FullName ?? t.Name;
                    string low = n.ToLowerInvariant();
                    if (!Keys.Any(k => low.Contains(k))) continue;
                    sb.AppendLine("[" + an + "] " + n);
                    if (++lines > 4000) break;

                    // Поля и свойства — только для самых интересных классов
                    if (low.Contains("player") || low.Contains("locomotion"))
                    {
                        try
                        {
                            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
                                sb.AppendLine("    field " + f.FieldType.Name + " " + f.Name);
                            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
                                sb.AppendLine("    prop  " + p.PropertyType.Name + " " + p.Name);
                        }
                        catch { }
                    }
                }
            }

            string[] paths =
            {
                "/sdcard/Download/gilla_dump.txt",
                "/storage/emulated/0/Download/gilla_dump.txt",
                Path.Combine(AppContext.BaseDirectory, "gilla_dump.txt")
            };
            foreach (var p in paths)
            {
                try
                {
                
                    File.WriteAllText(p, sb.ToString());
                    LoggerInstance.Msg("Saved: " + p);
                    return;
                }
                catch (Exception e) { LoggerInstance.Warning("Cannot write " + p + ": " + e.Message); }
            }
        }
    }
}

