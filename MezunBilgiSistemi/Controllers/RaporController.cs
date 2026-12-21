using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MezunBilgiSistemi.Controllers
{
    [Authorize(Roles = "Yönetici")]
    public class RaporController : Controller
    {
        private readonly MezunContext _db;

        public RaporController(MezunContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> ExcelIndir(string? arama, string? onayDurumu)
        {
            var sorgu = _db.Kullanicilar
                .Include(k => k.Sehir)
                .Include(k => k.Departman)
                .Include(k => k.Durum)
                .Include(k => k.Belgeler)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string temizArama = arama.Trim().ToLower();
                sorgu = sorgu.Where(k =>
                    k.AdSoyad.ToLower().Contains(temizArama) ||
                    k.Email.ToLower().Contains(temizArama) ||
                    (k.CalistigiKurum != null && k.CalistigiKurum.ToLower().Contains(temizArama)) ||
                    (k.Unvan != null && k.Unvan.ToLower().Contains(temizArama)));
            }

            if (!string.IsNullOrWhiteSpace(onayDurumu) && onayDurumu != "Tümü")
            {
                if (onayDurumu == "Beklemede")
                {
                    sorgu = sorgu.Where(k =>
                        k.OnayDurumu == "Beklemede" ||
                        string.IsNullOrEmpty(k.OnayDurumu));
                }
                else
                {
                    sorgu = sorgu.Where(k => k.OnayDurumu == onayDurumu);
                }
            }

            var liste = await sorgu.OrderBy(k => k.AdSoyad).ToListAsync();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Mezun Kayıtları");

            string[] basliklar =
            {
                "Ad Soyad", "E-posta", "Şehir", "Bölüm", "Öğrenim Durumu",
                "Mezuniyet Yılı", "Çalışma Durumu", "Kurum", "Ünvan",
                "Admin Onayı", "Reddetme Sebebi", "Yüklenen Belge Sayısı"
            };

            for (int col = 0; col < basliklar.Length; col++)
            {
                var cell = ws.Cell(1, col + 1);
                cell.Value = basliklar[col];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.DarkBlue;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            int row = 2;
            foreach (var k in liste)
            {
                string onayMetni = string.IsNullOrWhiteSpace(k.OnayDurumu) ? "Beklemede" : k.OnayDurumu;
                string reddetmeSebebiMetni = onayMetni == "Reddedildi" && !string.IsNullOrWhiteSpace(k.ReddetmeSebebi)
                    ? k.ReddetmeSebebi
                    : "-";

                ws.Cell(row, 1).Value = k.AdSoyad;
                ws.Cell(row, 2).Value = k.Email;
                ws.Cell(row, 3).Value = k.Sehir?.SehirAdi ?? "-";
                ws.Cell(row, 4).Value = k.Departman?.DepartmanAdi ?? "-";
                ws.Cell(row, 5).Value = k.OgrenimDurumu ?? "-";
                ws.Cell(row, 6).Value = k.MezuniyetYili;
                ws.Cell(row, 7).Value = k.Durum?.DurumAdi ?? "-";
                ws.Cell(row, 8).Value = k.CalistigiKurum ?? "-";
                ws.Cell(row, 9).Value = k.Unvan ?? "-";
                ws.Cell(row, 10).Value = onayMetni;
                ws.Cell(row, 11).Value = reddetmeSebebiMetni;
                ws.Cell(row, 12).Value = k.Belgeler?.Count ?? 0;
                row++;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            var dosyaAdi = $"Kayit_Listesi_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                dosyaAdi);
        }

        [HttpGet]
        public async Task<IActionResult> PdfRapor(string? arama, string? onayDurumu)
        {
            var sorgu = _db.Kullanicilar
                .Include(k => k.Belgeler)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string temizArama = arama.Trim().ToLower();
                sorgu = sorgu.Where(k =>
                    k.AdSoyad.ToLower().Contains(temizArama) ||
                    k.Email.ToLower().Contains(temizArama) ||
                    (k.CalistigiKurum != null && k.CalistigiKurum.ToLower().Contains(temizArama)) ||
                    (k.Unvan != null && k.Unvan.ToLower().Contains(temizArama)));
            }

            if (!string.IsNullOrWhiteSpace(onayDurumu) && onayDurumu != "Tümü")
            {
                if (onayDurumu == "Beklemede")
                {
                    sorgu = sorgu.Where(k =>
                        k.OnayDurumu == "Beklemede" ||
                        string.IsNullOrEmpty(k.OnayDurumu));
                }
                else
                {
                    sorgu = sorgu.Where(k => k.OnayDurumu == onayDurumu);
                }
            }

            var kayitlar = await sorgu.OrderBy(k => k.AdSoyad).ToListAsync();
            var olusturmaZamani = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("Mezun Bilgi Sistemi - Onay ve Belge Durum Raporu")
                            .FontSize(15).Bold().FontColor(Colors.Blue.Darken2);
                        col.Item().Text($"Kurum / Proje: Mezun Bilgi Sistemi  |  Oluşturulma: {olusturmaZamani}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    });

                    page.Content().PaddingVertical(8).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.5f);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                                .Text("Ad Soyad").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                                .Text("Başvuru Tarihi").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                                .Text("Admin Onayı").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                                .Text("Reddetme Sebebi").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Darken2).Padding(6)
                                .Text("Belge Durumu").Bold().FontColor(Colors.White);
                        });

                        foreach (var k in kayitlar)
                        {
                            int belgeSayisi = k.Belgeler?.Count ?? 0;
                            var belgeMetni = belgeSayisi > 0
                                ? $"{belgeSayisi} Belge Yüklendi"
                                : "Belge Yok";

                            var onayMetni = string.IsNullOrWhiteSpace(k.OnayDurumu)
                                ? "Beklemede"
                                : k.OnayDurumu;

                            var reddetmeSebebiMetni = onayMetni == "Reddedildi" && !string.IsNullOrWhiteSpace(k.ReddetmeSebebi)
                                ? k.ReddetmeSebebi
                                : "-";

                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(k.AdSoyad);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(k.KayitTarihi.ToString("dd.MM.yyyy"));
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(onayMetni);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(reddetmeSebebiMetni);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(belgeMetni);
                        }
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("Mezun Bilgi Sistemi").FontSize(9).FontColor(Colors.Grey.Darken1);
                        row.RelativeItem().AlignRight().Text(text =>
                        {
                            text.Span("Sayfa ").FontSize(9);
                            text.CurrentPageNumber().FontSize(9).Bold();
                            text.Span(" / ").FontSize(9);
                            text.TotalPages().FontSize(9).Bold();
                        });
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Mezun_Raporu_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}