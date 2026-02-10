using Microsoft.AspNetCore.Mvc;
using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using System.Linq;
using Microsoft.AspNetCore.Http;
using System;

namespace Team_CAnchor.Controllers
{
    [Route("Legal")]
    public class LegalController : Controller
    {
        private readonly FrieghtManagementContext _context;

        public LegalController(FrieghtManagementContext context)
        {
            _context = context;
        }

        [HttpGet("Dashboard")]
        public IActionResult Dashboard(int? selectedId)
        {
            // Fetch all contracts pending legal review
            var contracts = _context.Contracts.Where(c => c.Status == "Sent to Legal")
                .OrderByDescending(c => c.SubmittedOn)
                .ToList();

            if (selectedId.HasValue)
            {
                // Find the specific contract so the View can show the DraftBody content
                var selected = contracts.FirstOrDefault(c => c.ContractId == selectedId.Value);
                ViewData["SelectedContract"] = selected;
            }

            return View(contracts);
        }

        [HttpPost("Approve")]
        public IActionResult Approve(int contractId)
        {
            var contract = _context.Contracts.Find(contractId);
            if (contract != null)
            {
                contract.Status = "LEGAL APPROVED";

                // DYNAMIC LOGGING: Record the Legal Approval
                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = contract.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Legal_User",
                    Role = "Legal",
                    ActionPerformed = "Approved",
                    Remarks = "Legal terms verified and approved for Global Freight",
                    CheckDate = DateTime.Now
                });

                _context.SaveChanges();
                TempData["Message"] = "Contract approved and forwarded to Admin.";
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost("Reject")]
        public IActionResult Reject(int contractId)
        {
            var contract = _context.Contracts.Find(contractId);
            if (contract != null)
            {
                // If Legal rejects it, it goes straight back to Operations for drafting
                contract.Status = "Sent to Operations";

                // DYNAMIC LOGGING: Record the Legal Rejection
                _context.ComplianceLogs.Add(new ComplianceLog
                {
                    ContractNumber = contract.ContractNumber,
                    Username = HttpContext.Session.GetString("username") ?? "Legal_User",
                    Role = "Legal",
                    ActionPerformed = "Rejected",
                    Remarks = "Legal rejected the draft and sent back to Operations for corrections.",
                    CheckDate = DateTime.Now
                });

                _context.SaveChanges();
                TempData["Message"] = "Contract rejected and returned to Operations.";
            }
            return RedirectToAction("Dashboard");
        }
    }
}