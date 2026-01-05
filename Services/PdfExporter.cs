using BomMaster.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BomMaster.Services
{
    public static class PdfExporter
    {
        public static void ExportBom(ProjectHeader project, ObservableCollection<BomItem> rootItems, string filePath)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Alapvető beállítások (Margók, Betűtípus)
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    // --- FEJLÉC (Minden oldalon) ---
                    page.Header().Element(header => ComposeHeader(header, project));

                    // --- TARTALOM ---
                    page.Content().Element(content =>
                    {
                        content.PaddingVertical(1, Unit.Centimetre).Column(col =>
                        {
                            // 1. FEDLAP (Adatok)
                            ComposeCover(col, project);

                            col.Item().PageBreak(); // Új oldal

                            // 2. ÖSSZESÍTETT JEGYZÉK
                            col.Item().Text("Összesített Jegyzék").FontSize(16).SemiBold().FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(5).Element(e => ComposeSummaryTable(e, rootItems));

                            col.Item().PageBreak(); // Új oldal

                            // 3. FA STRUKTÚRA
                            col.Item().Text("Részletes Fa Struktúra").FontSize(16).SemiBold().FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(5).Element(e => ComposeTreeTable(e, rootItems));
                        });
                    });

                    // --- LÁBLÉC (Oldalszám) ---
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Oldal ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            })
            .GeneratePdf(filePath);
        }

        // --- FEJLÉC LOGIKA ---
        private static void ComposeHeader(IContainer container, ProjectHeader project)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text($"Projekt: {project.Name}").FontSize(14).SemiBold().FontColor(Colors.Blue.Darken2);
                    col.Item().Text($"Dátum: {DateTime.Now:yyyy-MM-dd}").FontSize(9).FontColor(Colors.Grey.Medium);
                });

                // Ide jöhet a logo később: row.ConstantItem(50).Image("logo.png");
            });
        }

        // --- FEDLAP LOGIKA ---
        private static void ComposeCover(ColumnDescriptor col, ProjectHeader project)
        {
            col.Item().PaddingTop(2, Unit.Centimetre).AlignCenter().Text("BOM Dokumentáció").FontSize(30).Bold().FontColor(Colors.Blue.Darken3);

            col.Item().PaddingTop(3, Unit.Centimetre).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(120);
                    columns.RelativeColumn();
                });

                // Segédfüggvény a sorokhoz
                void AddRow(string label, string value)
                {
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(label).Bold();
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(value);
                }

                AddRow("Projekt Neve:", project.Name);
                AddRow("Megrendelő:", project.Customer ?? "-");
                AddRow("Felelős:", project.Responsible ?? "-");
                AddRow("Létrehozva:", project.CreatedDate.ToString("yyyy-MM-dd"));
                AddRow("Leírás:", project.Description ?? "-");
            });
        }

        // --- ÖSSZESÍTŐ TÁBLÁZAT ---
        private static void ComposeSummaryTable(IContainer container, ObservableCollection<BomItem> rootItems)
        {
            // Adatok lapítása és csoportosítása (ugyanaz, mint Exceltnél)
            var flatList = new List<BomItem>();
            foreach (var item in rootItems) CollectItemsRecursively(item, flatList);

            var groupedItems = flatList
                .Where(x => x.Article != null)
                .GroupBy(x => x.Article.Sku)
                .Select(g => new
                {
                    Sku = g.Key,
                    Name = g.First().Article.Name,
                    TotalQty = g.Sum(x => x.Quantity),
                    UnitPrice = g.First().Article.Price,
                    TotalPrice = g.Sum(x => x.Quantity * x.Article.Price)
                })
                .OrderBy(x => x.Name)
                .ToList();

            container.Table(table =>
            {
                // Oszlopok definíciója
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(80);  // Cikkszám
                    columns.RelativeColumn();    // Név
                    columns.ConstantColumn(50);  // Menny
                    columns.ConstantColumn(80);  // Egységár
                    columns.ConstantColumn(80);  // Összár
                });

                // Fejléc
                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).Text("Cikkszám");
                    header.Cell().Element(CellStyle).Text("Megnevezés");
                    header.Cell().Element(CellStyle).AlignRight().Text("Menny.");
                    header.Cell().Element(CellStyle).AlignRight().Text("Egységár");
                    header.Cell().Element(CellStyle).AlignRight().Text("Össz. Ár");

                    static IContainer CellStyle(IContainer c) => c.Background(Colors.Grey.Lighten3).Padding(5).BorderBottom(1).BorderColor(Colors.Black);
                });

                // Sorok
                foreach (var item in groupedItems)
                {
                    table.Cell().Element(c => CellStyle(c)).Text(item.Sku);
                    table.Cell().Element(c => CellStyle(c)).Text(item.Name);
                    table.Cell().Element(c => CellStyle(c)).AlignRight().Text($"{item.TotalQty}");
                    table.Cell().Element(c => CellStyle(c)).AlignRight().Text($"{item.UnitPrice:N0} Ft");
                    table.Cell().Element(c => CellStyle(c)).AlignRight().Text($"{item.TotalPrice:N0} Ft");
                }

                static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
            });
        }

        // --- FA STRUKTÚRA TÁBLÁZAT ---
        private static void ComposeTreeTable(IContainer container, ObservableCollection<BomItem> rootItems)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3); // Struktúra (szélesebb)
                    columns.RelativeColumn(1); // Típus
                    columns.RelativeColumn(1); // Cikkszám
                    columns.ConstantColumn(40); // Db
                    columns.ConstantColumn(70); // Ár
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderStyle).Text("Struktúra / Megnevezés");
                    header.Cell().Element(HeaderStyle).Text("Típus");
                    header.Cell().Element(HeaderStyle).Text("Cikkszám");
                    header.Cell().Element(HeaderStyle).AlignRight().Text("Db");
                    header.Cell().Element(HeaderStyle).AlignRight().Text("Részösszeg");

                    static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Blue.Lighten4).Padding(5).BorderBottom(1).BorderColor(Colors.Black);
                });

                // Rekurzívan kiírjuk a sorokat
                foreach (var item in rootItems)
                {
                    WriteTreeRow(table, item, 0);
                }
            });
        }

        private static void WriteTreeRow(TableDescriptor table, BomItem item, int depth)
        {
            bool isGroup = item.Article == null;

            table.Cell().Element(c => RowStyle(c))
                 .PaddingLeft(depth * 10 + 5)
                 .Text(t =>
                 {
                     var textSpan = t.Span(item.Name);

                     if (isGroup)
                     {
                         textSpan.Bold();
                     }
                 });

            table.Cell().Element(c => RowStyle(c)).Text(isGroup ? "Csoport" : "Cikk").FontColor(Colors.Grey.Darken1).FontSize(9);
            table.Cell().Element(c => RowStyle(c)).Text(item.Article?.Sku ?? "-");
            table.Cell().Element(c => RowStyle(c)).AlignRight().Text($"{item.Quantity}");
            table.Cell().Element(c => RowStyle(c)).AlignRight().Text($"{item.TotalPrice:N0} Ft");

            // Child-ok rekurzívan
            foreach (var child in item.Children)
            {
                WriteTreeRow(table, child, depth + 1);
            }

            IContainer RowStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5).PaddingRight(5);
        }

        // Segéd a lapításhoz
        private static void CollectItemsRecursively(BomItem current, List<BomItem> list)
        {
            if (current.Article != null) list.Add(current);
            foreach (var child in current.Children) CollectItemsRecursively(child, list);
        }
    }
}