using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using iText.Html2pdf;

namespace Team_CAnchor.Controllers
{
    public class ClientController : Controller
    {
        private readonly FrieghtManagementContext _context;

        public ClientController(FrieghtManagementContext context)
        {
            _context = context;
        }

        public IActionResult ClientDashboard()
        {
            int currentId = HttpContext.Session.GetInt32("userId") ?? 0;
            if (currentId == 0) return RedirectToAction("Login", "Auth");

            var user = _context.Users.Find(currentId);
            ViewBag.ClientName = user?.CompanyName ?? user?.Username ?? string.Empty;//current user name 

            var requests = _context.Contracts
                .Where(r => r.userId == currentId)
                .OrderByDescending(r => r.SubmittedOn ?? DateTime.MinValue)
                .ToList();

            var today = DateTime.Now.Date;
            // UPDATED: Increased to 30 days to match Admin logic
            var alertThreshold = today.AddDays(30);

            // This finds the specific contract that needs a "Yes/No" renewal prompt
            var expiringContract = requests.FirstOrDefault(r =>
                (r.Status == "ACTIVE" || r.Status == "LEGAL APPROVED") &&
                r.EndDate.HasValue &&
                r.EndDate.Value.Date <= alertThreshold &&
                r.EndDate.Value.Date >= today &&
                !_context.RenewalAlerts.Any(a => a.contractId == r.ContractId));//no previous renewal alert 

            ViewBag.RenewalPrompt = expiringContract;
            ViewBag.TotalContracts = requests.Count;

            // UPDATED: Count for the alert box notification
            ViewBag.ExpiringSoonCount = requests.Count(r =>
                (r.Status == "ACTIVE" || r.Status == "LEGAL APPROVED") &&
                r.EndDate.HasValue &&
                r.EndDate.Value.Date <= alertThreshold &&
                r.EndDate.Value.Date >= today);

            return View(requests);
        }

        [HttpPost]
        public IActionResult HandleRenewal(int contractId, string decision)
        {
            var contract = _context.Contracts.Find(contractId);
            if (contract == null) return NotFound();

            if (decision == "Yes")
            {
                contract.Status = "For Renewal";
                // FIXED: Direct increment for whole number versioning
                contract.Version = contract.Version + 1;

                if (!_context.RenewalAlerts.Any(a => a.contractId == contractId))
                {
                    _context.RenewalAlerts.Add(new RenewalAlert
                    {
                        contractId = contract.ContractId,
                        contractNumber = contract.ContractNumber,
                        alertDate = DateTime.Now,
                        status = "RENEWAL_REQUESTED"
                    });
                }

                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = contract.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Client",
                    Role = "Client",
                    ActionPerformed = "Renewal Requested",
                    Remarks = $"Client opted to renew. Status changed to For Renewal. Next Version: V{contract.Version:0.0}",
                    CheckDate = DateTime.Now
                });

                TempData["Message"] = $"Renewal request for {contract.ContractNumber} sent. Next Version: V{contract.Version:0.0}";
            }
            else if (decision == "No")
            {
                contract.Status = "TERMINATION REQUESTED";

                if (!_context.RenewalAlerts.Any(a => a.contractId == contractId))
                {
                    _context.RenewalAlerts.Add(new RenewalAlert
                    {
                        contractId = contract.ContractId,
                        contractNumber = contract.ContractNumber,
                        alertDate = DateTime.Now,
                        status = "DECLINED"
                    });
                }

                TempData["Message"] = "You have opted not to renew. Termination request sent.";
            }

            _context.SaveChanges();
            return RedirectToAction("ClientDashboard");
        }

        [HttpPost]
        public IActionResult SubmitRequest(Contract request)
        {
            int? sessionUserId = HttpContext.Session.GetInt32("userId");
            if (sessionUserId == null || sessionUserId == 0) return RedirectToAction("Login", "Auth");

            if (request.EndDate <= request.StartDate)
            {
                TempData["Error"] = "Validation Error: End Date must be after the Start Date.";
                return RedirectToAction("ClientDashboard");
            }

            request.ContractNumber = $"CN-{DateTime.Now.Year}-{(_context.Contracts.Count() + 1):D2}";
            request.Status = "SUBMITTED";
            request.SubmittedOn = DateTime.Now;
            request.userId = sessionUserId.Value;
            request.Version = 1; // Base version 1.0

            _context.Contracts.Add(request);
            _context.SaveChanges();

            TempData["Message"] = "New contract request submitted successfully.";
            return RedirectToAction("ClientDashboard");
        }

        [HttpGet]
        public IActionResult DownloadContractPdf(int id)
        {
            int currentId = HttpContext.Session.GetInt32("userId") ?? 0;
            var c = _context.Contracts.FirstOrDefault(r => r.ContractId == id && r.userId == currentId);
            if (c == null) return RedirectToAction("ClientDashboard");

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