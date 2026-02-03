using ClearanceCycle.Application.Interfaces;
using ClearanceCycle.DataAcess.Implementation;
using ClearanceCycle.Domain.Entities;
using ClearanceCycle.WorkFlow.Models;
using MediatR.NotificationPublishers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.SqlServer.Server;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace ClearanceCycle.DataAcess.HangFireService
{
    public class HangeFireService : IHangFireService
    {
        private readonly ILogger<WriteRepository> _logger;
        private readonly IExternalService _externalService;
        private readonly AuthDbContext _context;
        private readonly IConfiguration _configuration;

        public HangeFireService(ILogger<WriteRepository> logger, IExternalService externalService, AuthDbContext context, IConfiguration configuration)
        {
            _logger = logger;
            _externalService = externalService;
            _context = context;
            _configuration = configuration;
        }
         #region Deactivate accounts 
        public async Task<bool> DeactivateAllEmployeeAccounts()
        {
            var requests = await GetAllRequestToDeactivate();
            if (!requests.Any())
                return false;

            try
            {
                var failedEmployees = new List<string>();

                foreach (var request in requests)
                {
                    try
                    {
                        var apiSuccess = await _externalService.DeactivateEmployeeBusinessAccount(request.Employee.HrId);
                        if (!apiSuccess)
                        {
                            failedEmployees.Add(request.Employee.HrId);
                            _logger.LogError($"Failed to deactivate Rms account for employee {request.Employee.HrId}");
                            continue;
                        }

                        request.Employee.Active = false;
                        request.IsResigneeAccountsClosed = true;
                        request.AccountsClosedAt = DateTime.Now;

                        await _externalService.DeactivateEmployeePortalAccounts(request.ResigneeHrId);
                        await _externalService.DeactivateEmployeeAmanCardAPI(request.Employee.NationalId);
                    }
                    catch (Exception ex)
                    {
                        failedEmployees.Add(request.Employee.HrId);
                        _logger.LogError(ex, $"Error processing employee {request.Employee.HrId}");
                    }
                }

                await _context.SaveChangesAsync();

                if (failedEmployees.Any())
                {
                    _logger.LogWarning($"Some employees failed to deactivate: {string.Join(", ", failedEmployees)}");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction failed while deactivating employee accounts");
                return false;
            }
        }

        private async Task<List<ClearanceRequest>> GetAllRequestToDeactivate()
        {

            var clearanceRequests = await _context.ClearanceRequests.Include(c => c.Employee)
                .Where(r => r.LastWorkingDayDate.Date <= DateTime.Today.Date &&
                                          !r.IsCanceled && !r.IsFinished && r.Employee.Active && !r.IsResigneeAccountsClosed).ToListAsync();

            return clearanceRequests;

        }
        #endregion

        #region Escalation Point
        public async Task ProcessEscalation()
        {
            var requests = await GetRequestToEscalation();
            {
                var to = new List<Recipient>();
                var body = _configuration["EmailTemplates:EscalationEmailBody"];
                var subject = _configuration["EmailTemplates:Subject"];
                foreach (var request in requests)
                {
                    List<int> pendingGroups = request.StepApprovalGroup.ApprovalGroups
                                                     .Where(ag => !ag.IsApproved)
                                                     .Select(ag => ag.ApprovalGroupId)
                                                      .ToList();
                    var managers = await GetManagerToEscalate(request.Employee.MajourAreaId, request.Employee.CompanyId, pendingGroups);
                    var email = new EmailServiceDto
                    {
                        Email = new Email
                        {
                            HtmlBody = FormatEmailBody(body, request, managers),
                            Subject = subject,
                            To = managers.Select(man => new Recipient
                            {
                                Email_Address = new EmailAddress { Address = man }
                            }).ToList()
                        }
                    };
                    await _externalService.SendMails(email);
                }
            }
        }

        

        private string FormatEmailBody(string bodyTemplate, ClearanceRequest request, List<string> managers)
        {
            var body = bodyTemplate.Replace("[TeamName]", request.StepApprovalGroup.Name);
            return body;
        }
        private async Task<List<ClearanceRequest>> GetRequestToEscalation()
        {
            DateTime beforeTwoDays = DateTime.Today.AddDays(-2);

            return await _context.ClearanceRequests
                                .Include(c => c.Employee)
                                  .Include(c => c.StepApprovalGroup)
                                   .ThenInclude(sg => sg.ApprovalGroups)
                                   .Where(c => !c.IsFinished && !c.IsCanceled && c.StepApprovalGroup.CreatedAt <= beforeTwoDays
                                     && c.StepApprovalGroup.ApprovalGroups.Any(ag => !ag.IsApproved))
                                     .ToListAsync();
        }


        private async Task<List<string>> GetManagerToEscalate(int majorArea, int company, List<int> approvalGroupIds)
        {

            var request = _context.EscalationPointEmployees
                .Include(x => x.ApprovalGroupEmployee)
                .Where(x => x.ApprovalGroupEmployee.MajourAreaId == majorArea
                    && x.ApprovalGroupEmployee.CompanyId == company
                            // && approvalGroupIds.Contains(x.ApprovalGroupEmployee.ApprovalGroupId)
                            );

            var allManagers = await request.ToListAsync();
            List<string> filteredManagers = allManagers
                .Where(x => approvalGroupIds.Contains(x.ApprovalGroupEmployee.ApprovalGroupId))
                .Select(x => x.Email)
                .ToList();
            return filteredManagers;

            //request = request.Where(x => approvalGroupIds.Contains(x.ApprovalGroupEmployee.ApprovalGroupId));


            //return await request.Select(x => x.Email)
            // .ToListAsync();
        }

        

        #endregion


        public async Task SendNotificationifClearancePending()
        {

        }

        public async Task SendLastWorkingDateEmployees()
        {
            var employees = await GetEmployeesAboutToLeave();
            /*
            var testEmp = _context.Employees.Where(e => e.HrId == "94455").FirstOrDefault();
            if (testEmp != null) { employees.Add(new LastWorkingDayEmployee
            {
                Name = testEmp.FullName,
                HrId = testEmp.HrId,
                NationalId = testEmp.NationalId,
                Email = testEmp.Email,
                Username = testEmp.UserName,
                Phone = testEmp.Phone,
                Company = "",
                LastWorkingDay = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"),
                Department = _context.Departments.Where(d => d.Id == testEmp.DepartmentId).Select(d => d.Name).FirstOrDefault(),
                SubDepartment = _context.SubDepartments.Where(sd => sd.Id == testEmp.SubDepartmentId).Select(sd => sd.Name).FirstOrDefault(),
            });
            }
            /**/
            if (employees.Count == 0)
            {
                _logger.LogWarning("There is no employees to send");
                return;
            }
            var emailToSend = PrepareEmailToSend(employees);
            var mailDto = new EmailServiceDto
            {
                Email = emailToSend
            };
            await _externalService.SendMails(mailDto);
        }
        private async Task<List<LastWorkingDayEmployee>> GetEmployeesAboutToLeave()
        {
            var tomorrow = DateTime.Today.AddDays(1);
            return await _context.ClearanceRequests
                                    .AsNoTracking()
                                    .Where(r => r.LastWorkingDayDate.Date == tomorrow && !r.IsCanceled)
                                    .Select(r => new LastWorkingDayEmployee
                                    {
                                        Name = r.ResigneeName,
                                        HrId = r.ResigneeHrId,
                                        NationalId = r.Employee.NationalId,
                                        Email = r.Employee.Email,
                                        Username = r.Employee.UserName,
                                        Phone = r.Employee.Phone,
                                        Company = r.CompanyName,
                                        LastWorkingDay = r.LastWorkingDayDate.ToString("dd/MM/yyyy"),
                                        Department = r.Employee.Department.Name,
                                        SubDepartment = r.Employee.SubDepartment.Name,
                                    })
                                    .ToListAsync();
        }

        private Email PrepareEmailToSend(List<LastWorkingDayEmployee> employees)
        {
            var subject = $"Resigned Employees - Last Day : {DateTime.Today.AddDays(1):dd/MM/yyyy}";
            var htmlBody = @$"
                            <!DOCTYPE html>
                            <html lang='en'>
                            <head>
                                <meta charset='UTF-8'>
                                <style>
                                    body {{
                                        font-family: Arial, sans-serif;
                                        font-size: 14px;
                                        color: #333;
                                    }}

                                    h3 {{
                                        color: #2c3e50;
                                    }}

                                    table {{
                                        border-collapse: collapse;
                                        width: 100%;
                                        margin-top: 15px;
                                    }}

                                    th, td {{
                                        border: 1px solid #ddd;
                                        text-align: left;
                                        padding: 8px;
                                    }}

                                    th {{
                                        background-color: #f4f6f8;
                                        font-weight: bold;
                                    }}

                                    tr:nth-child(even) {{
                                        background-color: #f9f9f9;
                                    }}

                                    .footer {{
                                        margin-top: 20px;
                                        color: #555;
                                    }}
                                </style>
                            </head>
                            <body>
                                <p>Dear Team,</p>

                                <p>
                                    Please find below the list of employees whose <strong>last working day</strong> will be <strong>tomorrow</strong>.
                                </p>

                                <table>
                                    <thead>
                                        <tr>
                                            <th>Hr Id</th>
                                            <th>Name</th>
                                            <th>National Id</th>
                                            <th>Email</th>
                                            <th>Username</th>
                                            <th>Phone</th>
                                            <th>Company</th>
                                            <th>Department</th>
                                            <th>Sub Department</th>
                                            <th>Last Working Day</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        {string.Join("", employees.Select(e => $@"
                                            <tr>
                                                <td>{e.HrId}</td>
                                                <td>{e.Name}</td>
                                                <td>{e.NationalId}</td>
                                                <td>{e.Email}</td>
                                                <td>{e.Username}</td>
                                                <td>{e.Phone}</td>
                                                <td>{e.Company}</td>
                                                <td>{e.Department}</td>
                                                <td>{e.SubDepartment}</td>
                                                <td>{e.LastWorkingDay}</td>
                                            </tr>
                                        "))}
                                    </tbody>
                                </table>

                                <p class='footer'>
                                    Best regards<br>
                                </p>
                            </body>
                            </html>";
            var ccs = (_configuration["LastDayEmailCC"] ?? "").Split(";");
            var ccList = new List<Recipient>();
            foreach (var cc in ccs)
            {
                if (!string.IsNullOrWhiteSpace(cc))
                {
                    ccList.Add(new Recipient()
                    {
                        Email_Address = new EmailAddress { Address = cc.Trim() }
                    });
                }
            }
            return new Email
            {
                HtmlBody = htmlBody,
                Subject = subject,
                Cc = ccList,
                To =
                [
                    new Recipient()
                    {
                        Email_Address = new EmailAddress { Address = _configuration["InfraMail"] }
                    }
                ]
            };
        }

    }
}
