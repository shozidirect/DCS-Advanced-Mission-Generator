using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows.Forms;

internal static class SmokeTest
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 1) throw new Exception("Pass the project root path.");
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "release", "DcsMissionGenerator.exe");
            exe = Path.GetFullPath(exe);
            Assembly asm = Assembly.LoadFrom(exe);
            Type formType = asm.GetType("DcsMissionGenerator.MainForm", true);
            Form form = (Form)Activator.CreateInstance(formType);
            form.Size = new System.Drawing.Size(1280, 780);
            form.Show();
            Application.DoEvents();
            if (!form.Visible || form.Text != "DCS MISSION GENERATOR  |  OPERATIONS LIBRARY") throw new Exception("Desktop form did not become visible with the expected title.");
            TabControl tabs = (TabControl)formType.GetField("tabs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            Application.DoEvents();
            if (tabs.TabPages.Count != 3 || tabs.GetTabRect(2).Right > tabs.ClientSize.Width) throw new Exception("Navigation tabs do not fit the tested desktop window.");
            FieldInfo field = formType.GetField("missions", BindingFlags.Instance | BindingFlags.NonPublic);
            IList list = (IList)field.GetValue(form);
            if (list.Count != 42) throw new Exception("Expected 42 indexed archives; found " + list.Count);
            int caucasus = 0, syria = 0, unreadable = 0;
            foreach (object item in list)
            {
                Type t = item.GetType();
                string map = (string)t.GetField("Map").GetValue(item);
                string error = (string)t.GetField("Error").GetValue(item);
                if (map == "Caucasus") caucasus++;
                else if (map == "Syria") syria++;
                else unreadable++;
                if (!String.IsNullOrEmpty(error)) unreadable++;
            }
            if (caucasus != 34 || syria != 8) throw new Exception("Unexpected map counts: Caucasus=" + caucasus + ", Syria=" + syria);
            if (unreadable != 0) throw new Exception("Unreadable/unknown mission records: " + unreadable);
            ComboBox theatre = (ComboBox)formType.GetField("mapFilter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            DataGridView missionGrid = (DataGridView)formType.GetField("missionGrid", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            theatre.SelectedItem = "Caucasus";
            if (missionGrid.Rows.Count != 34) throw new Exception("Caucasus filter returned " + missionGrid.Rows.Count + " rows, expected 34.");
            theatre.SelectedItem = "Syria";
            if (missionGrid.Rows.Count != 8) throw new Exception("Syria filter returned " + missionGrid.Rows.Count + " rows, expected 8.");
            theatre.SelectedIndex = 0;
            FieldInfo assetField = formType.GetField("assets", BindingFlags.Instance | BindingFlags.NonPublic);
            IList assetList = (IList)assetField.GetValue(form);
            bool hasM92 = assetList.Cast<object>().Any(x => (string)x.GetType().GetField("Pack").GetValue(x) == "M92 Asset Pack MOD");
            bool hasCurrentHill = assetList.Cast<object>().Any(x => ((string)x.GetType().GetField("Pack").GetValue(x)).StartsWith("CH Military Asset Pack", StringComparison.Ordinal));
            if (assetList.Count < 100 || !hasM92 || !hasCurrentHill) throw new Exception("Static Lua asset catalogue is incomplete: records=" + assetList.Count + ", M92=" + hasM92 + ", CurrentHill=" + hasCurrentHill);
            string source = (string)list[0].GetType().GetField("Path").GetValue(list[0]);
            string temp = Path.Combine(Path.GetTempPath(), "DcsMissionGeneratorTest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                string first = DcsMissionGenerator.MissionFileOperations.ExportCopy(source, temp);
                string second = DcsMissionGenerator.MissionFileOperations.ExportCopy(source, temp);
                if (first == second || !File.Exists(first) || !File.Exists(second)) throw new Exception("Export did not create distinct copies.");
                byte[] original = File.ReadAllBytes(source);
                if (!original.SequenceEqual(File.ReadAllBytes(first)) || !original.SequenceEqual(File.ReadAllBytes(second))) throw new Exception("Exported archive differs from its source.");
            }
            finally { Directory.Delete(temp, true); }
            form.Dispose();
            Console.WriteLine("PASS: WinForms form constructed and indexed 42 mission archives.");
            Console.WriteLine("PASS: form showed at 1280x780 and all three navigation tabs fit.");
            Console.WriteLine("PASS: 34 Caucasus and 8 Syria entries including the two generated examples.");
            Console.WriteLine("PASS: all archive mission entries and theatre fields were readable.");
            Console.WriteLine("PASS: theatre filters return the expected Caucasus and Syria mission counts.");
            Console.WriteLine("PASS: CH and M92 candidate IDs were indexed from local Lua files (unverified in DCS).");
            Console.WriteLine("PASS: export created distinct byte-identical copies without overwriting.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex);
            return 1;
        }
    }
}

