# 🛠️ BomMaster - Bill of Materials Manager

**BomMaster** egy modern, WPF alapú asztali alkalmazás, amelyet anyagjegyzékek (BOM) gyors és átlátható kezelésére fejlesztettem. A szoftver lehetővé teszi hierarchikus fastruktúrák építését, árak automatikus kalkulációját, valamint PDF és Excel riportok generálását.

## ✨ Főbb Funkciók

* **🗄️ Projektkezelés:** Projektek létrehozása, megnyitása és menedzselése SQLite adatbázisban.
* **🌳 Hierarchikus Szerkesztő:**
    * Drag & Drop (Fogd és Vidd) támogatás az elemek mozgatására.
    * Korlátlan mélységű fastruktúra (Főegység -> Alcsoport -> Alkatrész).
    * Dupla kattintás elleni védelem és stabil megjelenítés.
* **💰 Automatikus Árkalkuláció:** A szülő elemek ára automatikusan frissül a gyerek elemek (alkatrészek) ára és mennyisége alapján.
* **🔍 Keresés:** Valós idejű keresés a cikktörzsben és a projektek között.
* **📊 Exportálás:**
    * **Excel (.xlsx):** Szerkeszthető adatlapok (Összesítő + Fastruktúra nézet).
    * **PDF (.pdf):** Nyomdakész dokumentáció fedlappal, tartalomjegyzékkel és stílusos táblázatokkal.

## 🚀 Felhasznált Technológiák

A projekt a következő modern technológiákra és csomagokra épül:

* **Keretrendszer:** .NET 6 / .NET 7 / .NET 8 (WPF)
* **Adatbázis:** SQLite + Entity Framework Core
* **Excel Kezelés:** [ClosedXML]
* **PDF Generálás:** [QuestPDF]
