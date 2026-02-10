using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using iText.Html2pdf;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.IO;

namespace Team_CAnchor.Controllers
{
    [Route("Operations")]
    public class OpsController : Controller
    {
        private readonly FrieghtManagementContext _context;

        public OpsController(FrieghtManagementContext context)
        {
            _context = context;
        }

        [HttpGet("OpsDashboard")]
        public IActionResult OpsDashboard(int? selectedId)
        {
            // 1. Filtered to EXCLUDE "SUBMITTED" (prevents direct reflection)
            // 2. Ordered by Descending (puts newest on top)
            var contracts = _context.Contracts
                .Where(c => c.Status == "Sent to Operations" ||
                            c.Status == "For Renewal" ||
                            c.Status == "Draft Created")
                .OrderByDescending(c => c.SubmittedOn)
                .ToList();

            if (selectedId.HasValue)
            {
                var selected = _context.Contracts.FirstOrDefault(c => c.ContractId == selectedId.Value);

                if (selected != null && selected.Status == "For Renewal")
                {
                    // Start Date logic: Day after previous End Date
                    DateTime suggestedStart = selected.EndDate?.AddDays(1) ?? DateTime.Now;
                    // End Date logic: Exactly one year later
                    DateTime suggestedEnd = suggestedStart.AddYears(1);

                    ViewBag.SuggestedStart = suggestedStart.ToString("yyyy-MM-dd");
                    ViewBag.SuggestedEnd = suggestedEnd.ToString("yyyy-MM-dd");
                }

                ViewData["SelectedContract"] = selected;
            }

            return View("~/Views/Operations/OpsDashboard.cshtml", contracts);
        }
        [HttpPost("SaveDraft")]
        public IActionResult SaveDraft(int contractId, string draftBody, DateTime startDate, DateTime endDate)
        {
            var contract = _context.Contracts.Find(contractId);
            if (contract == null) return NotFound();

            if (endDate <= startDate)
            {
                TempData["Error"] = "Error: End Date cannot be before or equal to Start Date.";
                return RedirectToAction("OpsDashboard", new { selectedId = contractId });
            }

            // If it was a renewal, mark the alert as completed so the popup stops showing for the client
            if (contract.Status == "For Renewal")
            {
                var alert = _context.RenewalAlerts.FirstOrDefault(a => a.contractId == contractId);
                if (alert != null)
                {
                    alert.status = "Completed"; // Or whatever flag you use to hide the alert
                }
            }

            contract.StartDate = startDate;
            contract.EndDate = endDate;
            contract.Status = "Draft Created";
            contract.DraftBody = draftBody;

            _context.ComplianceLogs.Add(new ComplianceLog
            {
                ContractNumber = contract.ContractNumber,
                Username = HttpContext.Session.GetString("username") ?? "ops",
                Role = "Operations",
                ActionPerformed = "Drafted/Modified Dates",
                Remarks = $"Dates updated: {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}. Version: V{(contract.Version):0.0}",
                CheckDate = DateTime.Now
            });

            _context.SaveChanges();
            return RedirectToAction("OpsDashboard", new { selectedId = contractId });
        }

        [HttpPost("SendToLegal")]
        public IActionResult SendToLegal(int contractId, string draftBody)
        {
            var contract = _context.Contracts.Find(contractId);
            if (contract != null)
            {
                contract.DraftBody = draftBody;
                contract.Status = "Sent to Legal";
                _context.SaveChanges();
            }
            return RedirectToAction("OpsDashboard");
        }

        [HttpGet("ExportPdf/{id}")]
        public IActionResult ExportPdf(int id)
        {
            var c = _context.Contracts.Find(id);
            if (c == null) return NotFound();

            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><style>");
            sb.Append("body { font-family: Arial, sans-serif; padding: 30px; line-height: 1.5; }");
            sb.Append(".header { text-align: center; border-bottom: 2px solid #6f42c1; padding-bottom: 10px; }");
            sb.Append(".title { color: #6f42c1; font-size: 24pt; font-weight: bold; margin: 0; }");
            sb.Append(".meta-table { width: 100%; margin-top: 10px; font-weight: bold; }");
            sb.Append(".section-box { background: #f8f9fa; border-left: 5px solid #6f42c1; padding: 10px; margin: 20px 0 10px 0; font-weight: bold; }");
            sb.Append(".content { padding: 10px; white-space: pre-wrap; border: 1px solid #eee; }");
            sb.Append("</style></head><body>");
            sb.Append("<div class='header'><h1 class='title'>FREIGHT CONTRACT</h1></div>");
            sb.Append("<table class='meta-table'><tr>");
            sb.Append($"<td>Contract Number: {c.ContractNumber}</td>");
            sb.Append($"<td style='text-align:right;'>Contract Version: V{c.Version:0.0}</td>");
            sb.Append("</tr></table>");
            sb.Append($"<p>This Agreement is entered into between <b>{c.ClientName}</b> and <b>CAnchor</b>.</p>");
            sb.Append("<div class='section-box'>CONTRACT INFORMATION</div>");
            sb.Append("<div class='content'>");
            sb.Append($"Client Name: {c.ClientName}<br/>Start Date: {c.StartDate:dd-MM-yyyy}<br/>End Date: {c.EndDate:dd-MM-yyyy}");
            sb.Append("</div>");
            sb.Append("<div class='section-box'>AGREEMENT TERMS</div>");
            sb.Append($"<div class='content'>{c.DraftBody}</div>");
            sb.Append("</body></html>");

            using (MemoryStream stream = new MemoryStream())
            {
                HtmlConverter.ConvertToPdf(sb.ToString(), stream);
                return File(stream.ToArray(), "application/pdf", $"Contract_{c.ContractNumber}.pdf");
            }
        }
    }
}