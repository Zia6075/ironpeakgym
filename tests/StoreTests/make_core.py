# Builds the non-WPF copy of desktop/Store.cs (drops every #region WPF-ONLY block) for logic tests
import re
src = open("../../desktop/Store.cs", encoding="utf-8").read()
core = re.sub(r"#region WPF-ONLY.*?#endregion\n?", "", src, flags=re.S)
open("StoreCore.cs", "w", encoding="utf-8").write(core)
print("StoreCore.cs written:", len(core), "chars; WPF refs left:", core.count("System.Windows"))
