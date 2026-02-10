using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using iText.Html2pdf;

namespace Team_CAnchor.Controllers
{
    public class AdminController : Controller
    {
        private readonly FrieghtManagementContext _context;

        public AdminController(FrieghtManagementContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("role") == "Admin";
        }

        public IActionResult Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var allContracts = _context.Contracts.ToList();
            DateTime today = DateTime.Now.Date;

            DateTime alertThreshold = today.AddDays(30);

            var expiringSoon = allContracts.Where(c =>
                (c.Status == "ACTIVE" || c.Status == "LEGAL APPROVED") &&
                c.EndDate.HasValue &&
                c.EndDate.Value.Date <= alertThreshold &&
                c.EndDate.Value.Date >= today).ToList();

            var viewModel = new AdminDashboardViewModel
            {
                TotalContracts = allContracts.Count(c => c.Status != "TERMINATED"),
                PendingReviews = allContracts.Count(c =>
                    c.Status == "SUBMITTED" ||
                    c.Status == "Draft Created" ||
                    c.Status == "Sent to Legal" ||
                    c.Status == "LEGAL APPROVED" ||
                    c.Status == "For Renewal" ||
                    c.Status == "Sent to Operations"),

                ExpiryAlerts = expiringSoon.Count,
                ActiveClients = allContracts.Select(c => c.ClientName).Distinct().Count(),
                RecentContracts = allContracts.OrderByDescending(c => c.SubmittedOn).ToList()
            };

            ViewData["ExpiringContracts"] = expiringSoon;
            return View(viewModel);
        }


        
        [HttpGet]
        public IActionResult Approval_Workflow(int? selectedId)//to get contracts approved by legal 
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");//validation check for admin session

            var contracts = _context.Contracts
                .Where(c => c.Status == "LEGAL APPROVED")
                .ToList();

            if (selectedId.HasValue)
            {
                ViewData["SelectedContract"] = contracts.FirstOrDefault(c => c.ContractId == selectedId.Value);
            }
            return View(contracts);
        }

        [HttpPost]
        public IActionResult PublishContract(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var contract = _context.Contracts.Find(id);
            if (contract != null)
            {
                contract.Status = "ACTIVE";
                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = contract.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Admin",
                    Role = "Admin",
                    ActionPerformed = "Published",
                    Remarks = "Contract finalized and officially published.",
                    CheckDate = DateTime.Now
                });
                _context.SaveChanges();
                TempData["Message"] = $"Contract {contract.ContractNumber} is now Active.";
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public IActionResult RejectFromAdmin(int id)                        
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var contract = _context.Contracts.Find(id);
            if (contract != null)
            {
                contract.Status = "Sent to Operations";
                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = contract.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Admin",
                    Role = "Admin",
                    ActionPerformed = "Rejected",
                    Remarks = "Legal approval rejected by Admin; sent back to Operations.",
                    CheckDate = DateTime.Now
                });
                _context.SaveChanges();
                TempData["Message"] = $"Contract {contract.ContractNumber} sent back to Operations.";
            }
            return RedirectToAction("Approval_Workflow");
        }

        public IActionResult Compliance_Audit()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            return View(_context.ComplianceLogs.OrderByDescending(l => l.CheckDate).ToList());
        }

        //.include to load related contract data along with main data (eager loading)
        public IActionResult Renewal_Alert()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var alertData = _context.RenewalAlerts
                .Include(a => a.Contract)
                // Sort by the primary key or date so the newest requests appear at the top
                .OrderByDescending(a => a.contractId)
                .Select(a => new RenewalAlertViewModel
                {
                    ContractId = a.contractId,
                    ContractNumber = a.contractNumber,
                    ClientName = a.Contract.ClientName,
                    ExpiryDate = a.alertDate,
                    AlertStatus = a.status
                }).ToList(); 

            return View(alertData);
        }

        //for renwal contracts by admin

        [HttpPost]
        public IActionResult ProcessSendForDrafting(int contractId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var contract = _context.Contracts.Find(contractId);
            if (contract != null)
            {
                // This is the ONLY status that makes it visible to Ops based on the filter above
                contract.Status = "For Renewal";

                // Remove the alert so it doesn't stay in the Admin's 'To-Do' list
                var alert = _context.RenewalAlerts.FirstOrDefault(a => a.contractId == contractId);
                if (alert != null) _context.RenewalAlerts.Remove(alert);

                _context.SaveChanges();
                TempData["Message"] = $"Renewal for {contract.ContractNumber} has been sent to Operations.";
            }
            return RedirectToAction("Renewal_Alert");
        }

        public IActionResult ViewContract(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            return View(_context.Contracts.FirstOrDefault(c => c.ContractId == id));
        }


        //for normal contracts by admin
        [HttpPost]
        public IActionResult SendToOperations(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var contract = _context.Contracts.Find(id);
            if (contract != null)
            {
                if (contract.Status != "For Renewal")
                {
                    contract.Status = "Sent to Operations";
                }
                _context.SaveChanges();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public IActionResult DeleteContract(int id, string reason)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var c = _context.Contracts.Find(id);
            if (c != null)
            {
                c.Status = "TERMINATED";
                c.TerminationReason = reason; // This saves the text from the modal

                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = c.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Admin",
                    Role = "Admin",
                    ActionPerformed = "TERMINATED",
                    Remarks = $"Contract terminated. Reason: {reason}",
                    CheckDate = DateTime.Now
                });

                _context.SaveChanges();
                TempData["Message"] = $"Contract {c.ContractNumber} has been terminated successfully.";
            }
            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public IActionResult DownloadContractPdf(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var c = _context.Contracts.FirstOrDefault(r => r.ContractId == id);
            if (c == null) return NotFound();//404 error if contract not found

            //like appending html content to string builder (dynamic data injection)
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
            sb.Append($"<td style='text-align:right;'>Version: V{c.Version:0.0}</td>");
            sb.Append("</tr></table>");
            sb.Append($"<p>Agreement between <b>{c.ClientName}</b> and <b>CAnchor</b>.</p>");
            sb.Append("<div class='section-box'>CONTRACT DETAILS</div>");
            sb.Append("<div class='content'>");
            sb.Append($"Client: {c.ClientName}<br/>Start: {c.StartDate:dd-MM-yyyy}<br/>End: {c.EndDate:dd-MM-yyyy}");
            sb.Append("</div>");
            sb.Append("<div class='section-box'>TERMS & CONDITIONS</div>");
            sb.Append($"<div class='content'>{(string.IsNullOrEmpty(c.DraftBody) ? "Draft content pending." : c.DraftBody)}</div>");
            sb.Append("</body></html>");

            //temporary memory stream to hold pdf data in server ram
            using (MemoryStream stream = new MemoryStream())
            {
                HtmlConverter.ConvertToPdf(sb.ToString(), stream);
                return File(stream.ToArray(), "application/pdf", $"Contract_{c.ContractNumber}.pdf");
            }
        }

        [HttpGet]
        public IActionResult DownloadAuditReport()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var logs = _context.ComplianceLogs.OrderByDescending(l => l.CheckDate).ToList();
            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><style>");
            sb.Append("body { font-family: Arial, sans-serif; padding: 20px; }");
            sb.Append("h1 { color: #6f42c1; text-align: center; border-bottom: 2px solid #6f42c1; padding-bottom: 10px; }");
            sb.Append("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
            sb.Append("th { background-color: #f8f9fa; color: #495057; padding: 10px; border: 1px solid #dee2e6; text-align: left; }");
            sb.Append("td { padding: 10px; border: 1px solid #dee2e6; font-size: 10pt; }");
            sb.Append("</style></head><body>");
            sb.Append("<h1>Compliance Audit Report</h1>");
            sb.Append($"<p>Generated: {DateTime.Now:yyyy-MM-dd HH:mm}</p>");
            sb.Append("<table><thead><tr><th>Date</th><th>User</th><th>Contract #</th><th>Action</th><th>Remarks</th></tr></thead><tbody>");
            foreach (var log in logs)//looks through each log entry and appends a table row with its details
            {
                sb.Append($"<tr><td>{log.CheckDate:yyyy-MM-dd HH:mm}</td><td>{log.Username}</td><td>{log.ContractNumber}</td><td>{log.ActionPerformed}</td><td>{log.Remarks}</td></tr>");
            }
            sb.Append("</tbody></table></body></html>");
            using (MemoryStream stream = new MemoryStream())
            {
                HtmlConverter.ConvertToPdf(sb.ToString(), stream);
                return File(stream.ToArray(), "application/pdf", $"Audit_Report_{DateTime.Now:yyyyMMdd}.pdf");
            }
        }
    }
}