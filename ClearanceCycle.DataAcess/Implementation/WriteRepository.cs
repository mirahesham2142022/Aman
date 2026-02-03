using System.IO.Compression;
using FluentValidation;

using ClearanceCycle.DataAcess.Enums;
using ClearanceCycle.Domain.Factories;

namespace ClearanceCycle.DataAcess.Implementation
{
    using ApprovalSystem.Services.Services.Interface;
    using Azure;
    using Azure.Core;
    using ClearanceCycle.Application.Dtos;
    using ClearanceCycle.Application.Interfaces;
    using ClearanceCycle.Application.UseCases.Commands;
    using ClearanceCycle.Domain.Entities;
    using ClearanceCycle.Domain.Enums;
    using MediatR;
    using Microsoft.AspNetCore.Http;
    using Microsoft.EntityFrameworkCore;
    using System.Linq.Expressions;
    using System.Numerics;

    public class WriteRepository : IWriteRepository
    {
        private readonly AuthDbContext _context;
        private readonly IApprovalCycleService _approvalCycleService;
        private static readonly string[] AllowedExtensions = [".JPEG", ".JPG", ".PNG", ".PDF", ".DOC", ".DOCX"];
        private static readonly string[] AllowedMimeTypes =
        [
            "image/jpeg",
            "image/png",
            "application/pdf",
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        ];
        private readonly IExternalService _externalService;
        private readonly IReadRepository _readRepository;

        public WriteRepository(AuthDbContext context, IApprovalCycleService approvalCycleService, IExternalService externalService, IReadRepository readRepository)
        {
            _context = context;
            _approvalCycleService = approvalCycleService;
            _externalService = externalService;
            _readRepository = readRepository;
        }
        #region Add New Clearance Request
        public async Task<int> AddAsync(ClearanceRequest clearanceRequest)
        {
            _context.ClearanceRequests.Add(clearanceRequest);

            var res = await _context.SaveChangesAsync();

            try
            {
                if (res > 0)
                {
                    var newRequest = await _context.ClearanceRequests
                        .OrderByDescending(c => c.Id)
                        .FirstOrDefaultAsync(c => c.ResigneeHrId == clearanceRequest.ResigneeHrId);
                    if (newRequest != null && newRequest.DirectManagerHrid != null)
                    {
                        await _externalService.SendNotification(new NotificationSR
                        {
                            EntryId = newRequest.Id,
                            HrId = "",
                            MgrHrId = newRequest.DirectManagerHrid,
                            SystemId = 12,
                            Message = "Pending Clearance Request for HRID " + newRequest.ResigneeHrId,
                            NotificationLinksId = 91,
                        });
                    }
                }
            }
            catch { }

            return res;
        }
        #endregion

        #region Approve Clearance Request
        public async Task<ReponseDto> ApproveRequest(ProcessClearanceActionCommand approveClearance)
        {

            ClearanceRequest? request = await _context.ClearanceRequests
                                                      .Include(c => c.Employee)
                                                      .Include(c => c.StepApprovalGroup)
                                                      .ThenInclude(s => s.ApprovalGroups)
                                                      .FirstOrDefaultAsync(c => c.Id == approveClearance.RequestId && !c.IsCanceled && !c.IsFinished);

            if (request == null)
            {
                throw new InvalidOperationException("Request Doesn't Exist");
            }

            var response = await _externalService.CheckonEmployee(request.Employee.HrId);
            if (response.Success)
            {
                return new ReponseDto
                {
                    Message = "Employee has Pending Investigation Must Finish it first",
                    Success = false,
                };
            }

            var approvalGroups = request.StepApprovalGroup?.ApprovalGroups;
            if (approvalGroups == null)
                throw new InvalidOperationException("Approval groups not found.");

            var approvalGroupToUpdate = approvalGroups.FirstOrDefault(a => a.ApprovalGroupId == approveClearance.ApprovalGroupId);
            if (approvalGroupToUpdate == null)
                throw new InvalidOperationException("Approval group not found.");
            if (approveClearance.ApprovalGroupId == (int)ApprovalGroups.PeopleOperation &&
                request.ResignationFileName == null)
            {
                return new ReponseDto
                {
                    Message = "You must upload the resignation file first to approve the Clearance Request",
                    Success = false,
                };
            }
            if (!approvalGroupToUpdate.IsApproved)
            {
                approvalGroupToUpdate.IsApproved = true;
                request.Status = ResignationStatus.PendingApprove;
            }


            bool allGroupsApproved = approvalGroups.All(a => a.IsApproved);

            if (allGroupsApproved || approvalGroups.Count == 1)
            {
                request.StepApprovalGroup.IsFinished = true;

                if (approveClearance.NextStepId.HasValue)
                {
                    var step = await _approvalCycleService.GetCurrentStepWithApprovalGroupIds(approveClearance.NextStepId);

                    var newStep = new StepApprovalGroup
                    {
                        CurrentStepId = approveClearance.NextStepId,
                        IsFinished = false,
                        CreatedAt = DateTime.UtcNow,
                        ApprovalGroups = step.Step.ApprovalGroupIds.Select(id => new StepApprovalAssignments
                        {
                            ApprovalGroupId = id,
                            IsApproved = false
                        }).ToList(),
                        Name = step.Step.Name
                    };

                    _context.StepApprovalGroups.Add(newStep);
                    await _context.SaveChangesAsync();

                    try
                    {
                        List<NotificationSR> notifications = new List<NotificationSR>();
                        if (newStep.Name.Contains("Second Manager"))
                        {
                            notifications.Add(new NotificationSR
                            {
                                EntryId = request.Id,
                                HrId = "",
                                MgrHrId = request.SecondManagerHrId,
                                SystemId = 12,
                                Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                NotificationLinksId = 92,
                            });
                        }
                        else if (newStep.Name.Contains("Direct Manager"))
                        {
                            notifications.Add(new NotificationSR
                            {
                                EntryId = request.Id,
                                HrId = "",
                                MgrHrId = request.DirectManagerHrid,
                                SystemId = 12,
                                Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                NotificationLinksId = 91,
                            });
                        }
                        else
                        {
                            ClearanceDetailsDto completeRequest = (ClearanceDetailsDto)(await _readRepository.GetRequestByID(request.Id, newStep.CurrentStepId.Value)).Data;
                            foreach (var group in newStep.ApprovalGroups)
                            {
                                if (!group.IsApproved)
                                {
                                    int linkId = 0;
                                    if (group.ApprovalGroupId == 69)
                                    {
                                        linkId = 93;
                                    }
                                    else if (group.ApprovalGroupId == 150)
                                    {
                                        linkId = 94;
                                    }
                                    else if (group.ApprovalGroupId == 74)
                                    {
                                        linkId = 95;
                                    }
                                    else if (group.ApprovalGroupId == 70)
                                    {
                                        linkId = 96;
                                    }
                                    else if (group.ApprovalGroupId == 71)
                                    {
                                        linkId = 97;
                                    }
                                    else if (group.ApprovalGroupId == 148)
                                    {
                                        linkId = 98;
                                    }
                                    else if (group.ApprovalGroupId == 73)
                                    {
                                        linkId = 99;
                                    }
                                    else if (group.ApprovalGroupId == 72)
                                    {
                                        linkId = 100;
                                    }
                                    else if (group.ApprovalGroupId == 68)
                                    {
                                        linkId = 101;
                                    }
                                    GetApprovalEmployeesQuery requestEmployees = new GetApprovalEmployeesQuery
                                    {
                                        GroupId = group.ApprovalGroupId,
                                        CompanyId = completeRequest.CompanyId,
                                        MajorAreaId = completeRequest.MajourAreaId
                                    };
                                    List<ApprovalEmployeesDto> employees = (List<ApprovalEmployeesDto>)(await _readRepository.GetApprovalEmployees(requestEmployees)).Data;
                                    foreach (var employee in employees)
                                    {
                                        notifications.Add(new NotificationSR
                                        {
                                            EntryId = request.Id,
                                            HrId = "",
                                            MgrHrId = employee.HrId,
                                            SystemId = 12,
                                            Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                            NotificationLinksId = linkId,
                                        });
                                    }
                                }
                            }
                        }
                        foreach (var notificaton in notifications)
                        {
                            await _externalService.SendNotification(notificaton);
                        }
                    }
                    catch { }

                    request.StepApprovalGroupId = newStep.Id;
                    await _externalService.SendSms(new SmsDto { mobileNumber = request.Employee.Phone, smsMsg = $"Your Clearance Request Is Pending Group {newStep.Name}" });
                }
                else
                {
                    request.IsFinished = true;
                    request.Status = ResignationStatus.Finished;
                }
            }

            if (await _context.SaveChangesAsync() > 0)
            {
                return new ReponseDto
                {
                    Message = "Request Approved Successfully",
                    Success = true,
                };
            }

            throw new InvalidOperationException("Failed to Save Request Data");
        }
        #endregion

        #region Approve Bulk

        public async Task<ReponseDto> ApproveBulkRequests(ApproveBulkClearanceCommand approveClearance,string groupName)
        {

            var requests = await _context.ClearanceRequests
                                                      .Include(c => c.Employee)
                                                      .Include(c => c.StepApprovalGroup)
                                                      .ThenInclude(s => s.ApprovalGroups)
                                                      .Where(c => approveClearance.RequestIds.Contains(c.Id) && !c.IsCanceled && !c.IsFinished)
                                                      .ToListAsync();

            if (requests == null || requests.Count == 0)
            {
                throw new InvalidOperationException("No requests found!");
            }
            int failedRequestsCount = 0;
            var nextStepId = _context.StepActions
                .Where(s => s.CurrentStepId == requests.First().StepApprovalGroup.CurrentStepId && s.ActionId == (int)Actions.Approve)
                .Select(s => s.NextStepId).FirstOrDefault();
            if (!nextStepId.HasValue)
                throw new InvalidOperationException("Can't approve requests!");
            var notifications = new List<NotificationSR>();
            var smsDtos = new List<SmsDto>();
            foreach (var request in requests)
            {
                var response = await _externalService.CheckonEmployee(request.Employee.HrId);
                if (response.Success)
                {
                    failedRequestsCount++;
                    continue;
                }

                var approvalGroups = request.StepApprovalGroup?.ApprovalGroups;
                if (approvalGroups == null)
                {
                    failedRequestsCount++;
                    continue;
                }

                var approvalGroupToUpdate = approvalGroups.FirstOrDefault(a => a.ApprovalGroupId == approveClearance.ApprovalGroupId);
                if (approvalGroupToUpdate == null)
                {
                    failedRequestsCount++;
                    continue;
                }

                if (!approvalGroupToUpdate.IsApproved)
                {
                    approvalGroupToUpdate.IsApproved = true;
                    request.Status = ResignationStatus.PendingApprove;
                }


                bool allGroupsApproved = approvalGroups.All(a => a.IsApproved);

                if (allGroupsApproved || approvalGroups.Count == 1)
                {
                    request.StepApprovalGroup.IsFinished = true;

                    
                    var step = await _approvalCycleService.GetCurrentStepWithApprovalGroupIds(nextStepId.Value);

                    var newStep = new StepApprovalGroup
                    {
                        CurrentStepId = nextStepId.Value,
                        IsFinished = false,
                        CreatedAt = DateTime.UtcNow,
                        ApprovalGroups = step.Step.ApprovalGroupIds.Select(id => new StepApprovalAssignments
                        {
                            ApprovalGroupId = id,
                            IsApproved = false
                        }).ToList(),
                        Name = step.Step.Name
                    };

                    _context.StepApprovalGroups.Add(newStep);
                    //await _context.SaveChangesAsync();
                    //add notifications
                    try
                    {
                        
                        if (newStep.Name.Contains("Second Manager"))
                        {
                            notifications.Add(new NotificationSR
                            {
                                EntryId = request.Id,
                                HrId = "",
                                MgrHrId = request.SecondManagerHrId,
                                SystemId = 12,
                                Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                NotificationLinksId = 92,
                            });
                        }
                        else if (newStep.Name.Contains("Direct Manager"))
                        {
                            notifications.Add(new NotificationSR
                            {
                                EntryId = request.Id,
                                HrId = "",
                                MgrHrId = request.DirectManagerHrid,
                                SystemId = 12,
                                Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                NotificationLinksId = 91,
                            });
                        }
                        else
                        {
                            ClearanceDetailsDto completeRequest = (ClearanceDetailsDto)(await _readRepository.GetRequestByID(request.Id, newStep.CurrentStepId.Value)).Data;
                            foreach (var group in newStep.ApprovalGroups)
                            {
                                if (!group.IsApproved)
                                {
                                    int linkId = 0;
                                    if (group.ApprovalGroupId == 69)
                                    {
                                        linkId = 93;
                                    }
                                    else if (group.ApprovalGroupId == 150)
                                    {
                                        linkId = 94;
                                    }
                                    else if (group.ApprovalGroupId == 74)
                                    {
                                        linkId = 95;
                                    }
                                    else if (group.ApprovalGroupId == 70)
                                    {
                                        linkId = 96;
                                    }
                                    else if (group.ApprovalGroupId == 71)
                                    {
                                        linkId = 97;
                                    }
                                    else if (group.ApprovalGroupId == 148)
                                    {
                                        linkId = 98;
                                    }
                                    else if (group.ApprovalGroupId == 73)
                                    {
                                        linkId = 99;
                                    }
                                    else if (group.ApprovalGroupId == 72)
                                    {
                                        linkId = 100;
                                    }
                                    else if (group.ApprovalGroupId == 68)
                                    {
                                        linkId = 101;
                                    }
                                    GetApprovalEmployeesQuery requestEmployees = new GetApprovalEmployeesQuery
                                    {
                                        GroupId = group.ApprovalGroupId,
                                        CompanyId = completeRequest.CompanyId,
                                        MajorAreaId = completeRequest.MajourAreaId
                                    };
                                    List<ApprovalEmployeesDto> employees = (List<ApprovalEmployeesDto>)(await _readRepository.GetApprovalEmployees(requestEmployees)).Data;
                                    foreach (var employee in employees)
                                    {
                                        notifications.Add(new NotificationSR
                                        {
                                            EntryId = request.Id,
                                            HrId = "",
                                            MgrHrId = employee.HrId,
                                            SystemId = 12,
                                            Message = "Pending Clearance Request for HRID " + request.ResigneeHrId,
                                            NotificationLinksId = linkId,
                                        });
                                    }
                                }
                            }
                        }
                    }
                    catch { }

                    request.StepApprovalGroup = newStep;
                    smsDtos.Add(new SmsDto { mobileNumber = request.Employee.Phone, smsMsg = $"Your Clearance Request Is Pending Group {newStep.Name}" });
                    _context.ClearanceHistories.Add(ClearanceHistoryFactory.Create(approveClearance.ActionBy, Domain.Enums.ActionType.Pending, "Request Approved Successfully", request.Id, groupName));
                }
            }
            //send all sms
            await _externalService.SendBulkSms(smsDtos);
            //send all notifications
            await _externalService.SendBulkNotification(notifications);
            
            var savedRecords = await _context.SaveChangesAsync();
            if (savedRecords > 0)
            {
                return new ReponseDto
                {
                    Message = $"Requests Approved : {requests.Count - failedRequestsCount} Successfully , Requests Failed : {failedRequestsCount}",
                    Success = true,
                };
            }

            throw new InvalidOperationException("Failed to Approve Requests");
        }
            
        #endregion
        
        #region Pending Clearance Request
        public async Task<ReponseDto> PendingRequest(ProcessClearanceActionCommand pendingClearance)
        {
            ClearanceRequest? request = await _context.ClearanceRequests
                                                      .Include(c => c.StepApprovalGroup)
                                                      .ThenInclude(s => s.ApprovalGroups)
                                                      .FirstOrDefaultAsync(c => c.Id == pendingClearance.RequestId && !c.IsCanceled);

            if (request == null)
            {
                throw new InvalidOperationException("Request Doesn't Exist");
            }

            request.Status = ResignationStatus.Pending;
            request.Comment = pendingClearance.Comment;


            if (await _context.SaveChangesAsync() > 0)
            {
                return new ReponseDto
                {
                    Message = "Request Pending Successfully",
                    Success = true,
                };
            }

            throw new InvalidOperationException("Failed to Save Request Data");

        }


        #endregion

        #region Add History
        public async Task<int> AddHistoryAsync(ClearanceHistory clearanceHistory)
        {
            _context.ClearanceHistories.Add(clearanceHistory);

            return await _context.SaveChangesAsync();


        }
        #endregion

        #region Cancel Request 
        public async Task<ReponseDto> CancelRequest(ProcessClearanceActionCommand cancelCleareance)
        {

            var request = await GetCleranceQuery(cancelCleareance.RequestId);

            if (request.IsCanceled)
            {
                return new ReponseDto
                {
                    Message = "request Already Canceled",
                    Success = false,
                };
            }
            request.Status = ResignationStatus.Canceled;
            request.IsCanceled = true;
            request.Employee.Active = true;

            if (await _context.SaveChangesAsync() < 0)
            {
                throw new InvalidOperationException("Failed to Save Request Data");
            }
            OpenTicketDto ticketDto = new OpenTicketDto
            {
                ResigneeHrID = request.ResigneeHrId,
                Subject = "Request to Open RmS Accounts ",
                Description = $"request for activation  accounts for RMS for this employee {request.ResigneeHrId}. Could you please assist in setting up the necessary accounts"
            };

            var response = await _externalService.OpenTicketAsync(ticketDto);
            if (response != null && response.Success)
            {
                return new ReponseDto
                {
                    Message = "request Canceled Successfully",
                    Success = true,
                };
            }
            else
            {
                return new ReponseDto
                {
                    Message = "Request canceled successfully, but failed to send RMS Account ticket.",
                    Success = true,
                };
            }
            throw new InvalidOperationException("Failed to Save Cancel Request Data");
        }

        #endregion

        #region Edit Last Working Date 
        public async Task<ReponseDto> UpdateLastWorkingDate(EditLastWorkingDateCommand editLastWorking)
        {
            ClearanceRequest? request = await GetCleranceQuery(editLastWorking.RequestId);


            request.LastWorkingDayDate = editLastWorking.LastWorkingDay;

            if (await _context.SaveChangesAsync() > 0)
            {
                return new ReponseDto
                {
                    Message = "Request Updated Successfully",
                    Success = true,
                };
            }

            throw new InvalidOperationException("Failed to Save Request Data");
        }

        #endregion

        public async Task<int> AddApprovalWithEscalationAsync(ApprovalGroupEmployeesDto request)
        {
            if (request == null || request.EscalationEmails == null)
            {
                throw new ArgumentException("Invalid request data.");
            }

            try
            {
                var approvalGroupEmployee = new ApprovalGroupEmployee
                {
                    ApprovalGroupId = request.ApprovalGroupId,
                    EmployeeId = request.EmployeeId,
                    IsActive = request.IsActive,
                    IsAdmin = request.IsAdmin,
                    CompanyId = request.CompanyId,
                    MajourAreaId = request.MajorAreaId,
                    EscalationPointEmployees = request.EscalationEmails.Select(email => new EscalationPointEmployee
                    {
                        //ApprovalGroupEmployeeId = approvalGroupEmployee.Id,
                        Email = email
                    }).ToList()
                };

                _context.ApprovalGroupEmployees.Add(approvalGroupEmployee);



                //_context.EscalationPointEmployees.AddRange(approvalGroupEmployee);
                await _context.SaveChangesAsync();

                return approvalGroupEmployee.Id;
            }
            catch
            {
                throw;
            }
        }


        public async Task<ReponseDto> UploadClearanceFile(UploadDocumentCommand uploadDocument)
        {
            var result = new ReponseDto();
            var request = await GetCleranceQuery(uploadDocument.RequestId);
            var res = await UploadedFile(uploadDocument.File);
            // if (res == null)
            // {
            //     result.Success = false;
            //     result.Message = "failed to uploaded file";
            // }

            request.ResignationFileName = res;
            var saved = await _context.SaveChangesAsync();
            if (saved > 0)
            {
                result.Success = true;
                result.Message = "File uploaded successfully";
                return result;
            }
            return result;
        }
        private async Task<string> UploadedFile(IFormFile file)
        {
            FileValidation(file);
            
            string fileExtension = Path.GetExtension(file.FileName).ToUpper();
            string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Resignations");
            string uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            if (!Path.GetFullPath(filePath).StartsWith(Path.GetFullPath(uploadsFolder)))
            {
                throw new InvalidOperationException("Invalid file path.");
            }

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                await file.CopyToAsync(stream);
            }

            return uniqueFileName;
        }

        private void FileValidation(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentNullException(nameof(file), "File is empty or null.");
            }
            if(file.Length > 5_000_000)
                throw new InvalidOperationException("File too large.");

            string ext = Path.GetExtension(file.FileName).ToUpper();

            if (!AllowedExtensions.Contains(ext))
                throw new InvalidOperationException("File extension is not supported.");
            
            if (!AllowedMimeTypes.Contains(file.ContentType))
                throw new InvalidOperationException("File extension is not supported.");
            
            //check for extensions using magic numbers 
            using var reader = new BinaryReader(file.OpenReadStream());
            var bytes = reader.ReadBytes(8);
            if (ext == ".JPG" || ext == ".JPEG")
            {
                if (bytes.Length < 3 || bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[2] != 0xFF)
                    throw new InvalidOperationException("File extension is not supported.");
            }
            else if (ext == ".PNG")
            {
                byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
                if (!bytes.Take(8).SequenceEqual(pngHeader))
                    throw new InvalidOperationException("File extension is not supported.");
            }
            else if (ext == ".PDF")
            {
                if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
                    throw new InvalidOperationException("File extension is not supported.");
            }
            else if (ext == ".DOC")
            {
                if (bytes.Length < 4 || bytes[0] != 0xD0 || bytes[1] != 0xCF || bytes[2] != 0x11 || bytes[3] != 0xE0)
                    throw new InvalidOperationException("File extension is not supported.");
            }
            else if (ext == ".DOCX")
            {
                if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B || bytes[2] != 0x03 || bytes[3] != 0x04)
                    throw new InvalidOperationException("File extension is not supported.");
                using (var zip = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read, true))
                {
                    bool hasWordFolder = zip.Entries.Any(e => e.FullName.StartsWith("word/"));
                    bool hasDocumentXml = zip.Entries.Any(e => e.FullName.Equals("word/document.xml", StringComparison.OrdinalIgnoreCase));

                    if (!hasWordFolder || !hasDocumentXml)
                        throw new InvalidOperationException("File extension is not supported.");
                }
            }
        }

        private async Task<ClearanceRequest> GetCleranceQuery(int requestId)
        {
            var request = await _context.ClearanceRequests.Include(x => x.Employee)
                                             .FirstOrDefaultAsync(c => c.Id == requestId && !c.IsFinished);

            if (request == null)
            {
                throw new InvalidOperationException("Request Doesn't Exist");
            }

            return request;

        }

    }
}
