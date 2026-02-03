
using ClearanceCycle.Domain.Enums;

namespace ClearanceCycle.DataAcess.Implementation
{
    public class ReadRepository : IReadRepository
    {
        private readonly AuthDbContext _context;
        private readonly IApprovalCycleService _approvalCycleService;
        public ReadRepository(AuthDbContext context, IApprovalCycleService approvalCycleService)
        {
            _context = context;
            _approvalCycleService = approvalCycleService;
        }
        private string FormatDate(DateTime date)
        {
            return date.ToString("dd-MM-yyyy");
        }
        #region get Request By Id
        public async Task<ResultDto<ClearanceDetailsDto>> GetRequestByID(int requestId, int stepId)
        {
            ClearanceCycle.WorkFlow.DTOs.ActionResponseDto stepActions = await _approvalCycleService.GetCurrentStepActions(stepId);
            var request = await _context.ClearanceRequests.Where(c => c.Id == requestId).AsNoTracking()
                                                          .Select(c => new
                                                          {

                                                              c.Id,
                                                              c.ResigneeHrId,
                                                              c.ResigneeName,
                                                              c.ClearanceReason.Reason,
                                                              c.LastWorkingDayDate,
                                                              c.CreatedAt,
                                                              StepName = c.StepApprovalGroup.Name,
                                                              CurrentStepId = c.StepApprovalGroup.CurrentStepId,
                                                              c.Status,
                                                              MajourArea = c.Employee.MajourArea.Name,
                                                              MajourAreaId = c.Employee.MajourArea.Id,
                                                              CompanyId = c.Employee.CompanyId,
                                                              SubDepartment = c.Employee.SubDepartment.Name,
                                                              Department = c.Employee.Department.Name,
                                                              c.ResignationFileName,
                                                              c.Comment,
                                                              FunctionName = c.Employee.Function != null ? c.Employee.Function.Name : "",
                                                              DirectManager = _context.Employees
                                                                                       .Where(e => e.HrId == c.DirectManagerHrid && e.Active)
                                                                                        .Select(e => e.FullName)
                                                                                        .FirstOrDefault(),
                                                              SecondManager = _context.Employees.Where(e => e.HrId == c.SecondManagerHrId && e.Active)
                                                                                        .Select(e => e.FullName)
                                                                                        .FirstOrDefault(),
                                                              Phone = c.Employee.Phone,
                                                              NationalID = _context.Employees.Where(e => e.HrId == c.ResigneeHrId)
                                                                                        .Select(e => e.NationalId)
                                                                                        .FirstOrDefault(),
                                                              Positions = _context.positions.Join(
                                                                                                _context.Employees,
                                                                                                p => p.Id,
                                                                                                e => e.EmployeePositionId,
                                                                                                (p, e) => new { Position = p, Employee = e }
                                                                                            )
                                                                                            .Where(x => x.Employee.HrId == c.ResigneeHrId)
                                                                                            .Select(x => x.Position.Name)
                                                                                            .FirstOrDefault(),
                                                              ApprovedByIT = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 70)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByFinance = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 71)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByCollection = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 74)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByWarehouse = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 148)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault()

                                                          }).FirstOrDefaultAsync();



            if (request == null) throw new InvalidOperationException(nameof(request));


            var result = new ClearanceDetailsDto
            {
                Id = request.Id,
                ResigneeHrId = request.ResigneeHrId,
                ResigneeName = request.ResigneeName,
                Comment = request.Comment,
                CreatedAt = FormatDate(request.CreatedAt),
                MajourArea = request.MajourArea,
                MajourAreaId = request.MajourAreaId,
                CompanyId = request.CompanyId,
                SubDepartment = request.SubDepartment,
                Department = request.Department,
                DirectManager = request.DirectManager,
                SecondManager = request.SecondManager,
                Reason = request.Reason.ToString(),
                LastWorkingDayDate = FormatDate(request.LastWorkingDayDate),
                Actions = stepActions.Actions,
                FunctionName = request.FunctionName,
                CurrentStepID = request.CurrentStepId ?? 0,
                Status = request.Status.ToString(),
                StepApprovalGroupName = request.StepName,
                Phone = request.Phone,
                ResignationFileName = request.ResignationFileName,
                NationalID = request.NationalID,
                Position = request.Positions,
                ApprovedByIT = request.ApprovedByIT,
                ApprovedByFinance = request.ApprovedByFinance,
                ApprovedByCollection = request.ApprovedByCollection,
                ApprovedByWarehouse = request.ApprovedByWarehouse
            };


            return new ResultDto<ClearanceDetailsDto>
            {

                Data = result,
                Success = true,

            };
        }
        //Mira
        public async Task<ResultDto<ClearanceDetailsDto>> GetRequestByHrId(string hrId)
        {
            var clearanceRequest = await _context.ClearanceRequests.Where(r => r.ResigneeHrId == hrId && (!r.IsCanceled && !r.IsFinished))
                                                .Include(r => r.StepApprovalGroup)
                                                .FirstOrDefaultAsync();
            if (clearanceRequest == null) throw new InvalidOperationException(nameof(clearanceRequest));
            if(clearanceRequest.StepApprovalGroup == null || !clearanceRequest.StepApprovalGroup.CurrentStepId.HasValue) 
                throw new InvalidOperationException(nameof(clearanceRequest.StepApprovalGroup));
            var stepActions = await _approvalCycleService.GetCurrentStepActions(clearanceRequest.StepApprovalGroup.CurrentStepId.Value);
            var request = await _context.ClearanceRequests.Where(c => c.Id == clearanceRequest.Id).AsNoTracking()
                                                          .Select(c => new
                                                          {

                                                              c.Id,
                                                              c.ResigneeHrId,
                                                              c.ResigneeName,
                                                              c.ClearanceReason.Reason,
                                                              c.LastWorkingDayDate,
                                                              c.CreatedAt,
                                                              StepName = c.StepApprovalGroup.Name,
                                                              CurrentStepId = c.StepApprovalGroup.CurrentStepId,
                                                              c.Status,
                                                              MajourArea = c.Employee.MajourArea.Name,
                                                              MajourAreaId = c.Employee.MajourArea.Id,
                                                              CompanyId = c.Employee.CompanyId,
                                                              SubDepartment = c.Employee.SubDepartment.Name,
                                                              Department = c.Employee.Department.Name,
                                                              c.ResignationFileName,
                                                              c.Comment,
                                                              FunctionName = c.Employee.Function != null ? c.Employee.Function.Name : "",
                                                              DirectManager = _context.Employees
                                                                                       .Where(e => e.HrId == c.DirectManagerHrid && e.Active)
                                                                                        .Select(e => e.FullName)
                                                                                        .FirstOrDefault(),
                                                              SecondManager = _context.Employees.Where(e => e.HrId == c.SecondManagerHrId && e.Active)
                                                                                        .Select(e => e.FullName)
                                                                                        .FirstOrDefault(),
                                                              Phone = c.Employee.Phone,
                                                              NationalID = _context.Employees.Where(e => e.HrId == c.ResigneeHrId)
                                                                                        .Select(e => e.NationalId)
                                                                                        .FirstOrDefault(),
                                                              Positions = _context.positions.Join(
                                                                                                _context.Employees,
                                                                                                p => p.Id,
                                                                                                e => e.EmployeePositionId,
                                                                                                (p, e) => new { Position = p, Employee = e }
                                                                                            )
                                                                                            .Where(x => x.Employee.HrId == c.ResigneeHrId)
                                                                                            .Select(x => x.Position.Name)
                                                                                            .FirstOrDefault(),
                                                              ApprovedByIT = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 70)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByFinance = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 71)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByCollection = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 74)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault(),
                                                              ApprovedByWarehouse = _context.StepApprovalAssignments.Where(a => a.StepApprovalGroupId == c.StepApprovalGroupId && a.ApprovalGroupId == 148)
                                                                    .Select(a => a.IsApproved)
                                                                    .FirstOrDefault()

                                                          }).FirstOrDefaultAsync();



            if (request == null) throw new InvalidOperationException(nameof(request));


            var result = new ClearanceDetailsDto
            {
                Id = request.Id,
                ResigneeHrId = request.ResigneeHrId,
                ResigneeName = request.ResigneeName,
                Comment = request.Comment,
                CreatedAt = FormatDate(request.CreatedAt),
                MajourArea = request.MajourArea,
                MajourAreaId = request.MajourAreaId,
                CompanyId = request.CompanyId,
                SubDepartment = request.SubDepartment,
                Department = request.Department,
                DirectManager = request.DirectManager,
                SecondManager = request.SecondManager,
                Reason = request.Reason.ToString(),
                LastWorkingDayDate = FormatDate(request.LastWorkingDayDate),
                Actions = stepActions.Actions,
                FunctionName = request.FunctionName,
                CurrentStepID = request.CurrentStepId ?? 0,
                Status = request.Status.ToString(),
                StepApprovalGroupName = request.StepName,
                Phone = request.Phone,
                ResignationFileName = request.ResignationFileName,
                NationalID = request.NationalID,
                Position = request.Positions,
                ApprovedByIT = request.ApprovedByIT,
                ApprovedByFinance = request.ApprovedByFinance,
                ApprovedByCollection = request.ApprovedByCollection,
                ApprovedByWarehouse = request.ApprovedByWarehouse
            };


            return new ResultDto<ClearanceDetailsDto>
            {

                Data = result,
                Success = true,

            };
        }

        private async Task<string> GetEmployeeName(string Hrid)
        {
            var employee = await _context.Employees.Where(e => e.HrId == Hrid && e.Active).
                Select(e => e.FullName).FirstOrDefaultAsync();
            return employee;
        }

        #endregion

        #region  old versionGet All Request
        //public async Task<ResultDto<ClearanceRequestsDto>> GetAllRequests(GetClearanceDataTableQuery query)
        //{

        //    IQueryable<ClearanceRequest> requests = GetClearanceQuey(query,false,false).AsNoTracking();

        //    requests = ApplyGroupFilter(requests, query);

        //    //var permissions =  GetAllPermissions(query.HrId, query.GroupId);
        //    // Apply company and major area filter
        //    if (query.GroupId > (int)ApprovalGroups.SecondManager)
        //    {
        //        requests = ApplyPermissionFilter(requests, query.HrId, query.GroupId);
        //    }
        //    // sorting
        //    if (!string.IsNullOrEmpty(query.SortField))
        //    {
        //        query.SortField = query.SortField.Trim();
        //        bool isAscending = query.SortType?.ToLower() == "asc";
        //        try
        //        {
        //            requests = isAscending
        //                ? requests.OrderByDynamic(query.SortField)
        //                : requests.OrderByDescendingDynamic(query.SortField);
        //        }
        //        catch
        //        {
        //            requests = requests.OrderBy(c => c.Id);
        //        }
        //    }
        //    // count total requests
        //    int totalRecords = await requests.CountAsync();

        //    if (totalRecords == 0)
        //    {
        //        return new ResultDto<ClearanceRequestsDto>
        //        {
        //            TotalRecords = 0,
        //            Success = true,

        //        };
        //    }

        //    // pagination
        //    var data = await requests.OrderBy(r => r.Id).Skip((query.PageNumber - 1) * query.RawsNumber).Take(query.RawsNumber)
        //                       .Select(c => new ClearanceRequestsDto
        //                       {
        //                           Id = c.Id,
        //                           HrId = c.ResigneeHrId,
        //                           CurrentStepName = c.StepApprovalGroup.Name,
        //                           Status = c.Status.ToString(),
        //                           Reason = c.ClearanceReason.Reason,
        //                           LastWorkingDayDate = c.LastWorkingDayDate.ToString("dd/MM/yyyy"),
        //                           Name = c.ResigneeName,
        //                           Department = c.Employee.Department.Name,
        //                           Company = c.CompanyName,
        //                           currentStepId = c.StepApprovalGroup.CurrentStepId



        //                       }).ToListAsync();


        //    return new ResultDto<ClearanceRequestsDto>
        //    {
        //        TotalRecords = totalRecords,
        //        Data = data,
        //        Success = true,

        //    };


        //}




        //public async Task<ResultDto<ClearanceRequestsDto>> GetAllFinishedRequests(GetClearanceDataTableQuery query)
        //{

        //    IQueryable<ClearanceRequest> requests = GetClearanceQuey(query, true, true).AsNoTracking();

        //    requests = ApplyGroupFilter(requests, query);



        //    // sorting
        //    if (!string.IsNullOrEmpty(query.SortField))
        //    {
        //        query.SortField = query.SortField.Trim();
        //        bool isAscending = query.SortType?.ToLower() == "asc";
        //        try
        //        {
        //            requests = isAscending
        //                ? requests.OrderByDynamic(query.SortField)
        //                : requests.OrderByDescendingDynamic(query.SortField);
        //        }
        //        catch
        //        {
        //            requests = requests.OrderBy(c => c.Id);
        //        }
        //    }
        //    // count total requests
        //    int totalRecords = await requests.CountAsync();

        //    if (totalRecords == 0)
        //    {
        //        return new ResultDto<ClearanceRequestsDto>
        //        {
        //            TotalRecords = 0,
        //            Success = true,

        //        };
        //    }

        //    // pagination
        //    var data = await requests.OrderBy(r => r.Id).Skip((query.PageNumber - 1) * query.RawsNumber).Take(query.RawsNumber)
        //                       .Select(c => new ClearanceRequestsDto
        //                       {
        //                           Id = c.Id,
        //                           HrId = c.ResigneeHrId,
        //                           CurrentStepName = c.StepApprovalGroup.Name,
        //                           Status = c.Status.ToString(),
        //                           Reason = c.ClearanceReason.Reason,
        //                           LastWorkingDayDate = c.LastWorkingDayDate.ToString("dd/MM/yyyy"),
        //                           Name = c.ResigneeName,
        //                           Department = c.Employee.Department.Name,
        //                           Company = c.CompanyName,
        //                           currentStepId = c.StepApprovalGroup.CurrentStepId



        //                       }).ToListAsync();


        //    return new ResultDto<ClearanceRequestsDto>
        //    {
        //        TotalRecords = totalRecords,
        //        Data = data,
        //        Success = true,

        //    };


        //}


        #endregion


        #region Check If Request Exist Before
        public async Task<bool> ExistsAsync(int resigneeId)
        {
            return await _context.ClearanceRequests.Where(c => c.EmployeeId == resigneeId && !c.IsCanceled && !c.IsFinished).AsNoTracking().AnyAsync();
        }

        #endregion

        #region Get Clearance Reasons
        public async Task<ResultDto<ClearanceReason>> GetReasons()
        {
            var reasons = await _context.ClearanceReasons.ToListAsync();
            return new ResultDto<ClearanceReason>
            {
                Data = reasons,
                Success = true,
            };
        }

        #endregion

        #region Get All Request history
        public async Task<ResultDto<RequestHistoryDto>> GetAllRequestHistory(GetRequestHistoryQuery query)
        {

            var requests = await _context.ClearanceHistories
                                                    .Where(r => r.ClearanceRequestId == query.RequestId).Select(x => new RequestHistoryDto
                                                    {
                                                        ActionAt = x.ActionAt.ToString("yyyy-MM-dd"),
                                                        ActionBy = x.ActionBy,
                                                        ActionType = x.ActionType.ToString(),
                                                        Comment = x.Comment,
                                                        GroupName = x.ApprovalGroup

                                                    }).AsNoTracking().ToListAsync();

            return new ResultDto<RequestHistoryDto>
            {
                Data = requests,
                Success = true,
                TotalRecords = requests.Count

            };

        }

        #endregion

        
        public async Task<ResultDto<ApprovalEmployeesDto>> GetApprovalEmployees(GetApprovalEmployeesQuery query)
        {
            var baseQuery = _context.ApprovalGroupEmployees
                                    .Where(a => query.MajorAreaId != null && query.CompanyId != null
                                        ? a.ApprovalGroupId == query.GroupId && a.MajourAreaId == query.MajorAreaId && a.CompanyId == query.CompanyId
                                        : a.ApprovalGroupId == query.GroupId)
                                    .Join(
                                        _context.Employees,
                                        age => age.EmployeeId,
                                        emp => emp.Id,
                                        (age, emp) => new { ApprovalGroupEmployee = age, Employee = emp }
                                    );

            // Then apply GroupBy + First in memory (after ToListAsync)
            var approvalEmployees = (await baseQuery
                                                    .AsNoTracking()
                                                    .ToListAsync())
                                                    .GroupBy(x => x.Employee.Id)
                                                    .Select(g => g.First())
                                                    .Select(x => new ApprovalEmployeesDto
                                                    {
                                                        HrId = x.Employee.HrId,
                                                        FullName = x.Employee.FullName,
                                                        ///Mira Comment 
                                                        Email = x.Employee.Email
                                                    })
                                                    .ToList();

            return new ResultDto<ApprovalEmployeesDto>
            {
                Data = approvalEmployees,
                Success = true,
                TotalRecords = approvalEmployees.Count()
            };

        }

        #endregion

        #region Get Approval GroupName With Id
        public async Task<string> GetGroupName(int id)
        {
            if (id == (int)ApprovalGroups.DirectManager)
            { return "Direct Manager"; }
            else if (id == (int)ApprovalGroups.SecondManager)
            { return "Second Manager"; }
            var result = await _context.ApprovalGroups.FirstOrDefaultAsync(a => a.Id == id && a.IsActive);
            if (result == null)
                throw new ArgumentNullException("Invalid Approval Group");
            return result.Name;

        }
        #endregion

        #region Get All  (new version )
        public async Task<ResultDto<ClearanceRequestsDto>> GetAllRequests(GetClearanceDataTableQuery query)
        {
            return await GetRequestsAsync(query, false);
        }

        public async Task<ResultDto<ClearanceRequestsDto>> GetAllFinishedRequests(GetClearanceDataTableQuery query)
        {
            return await GetRequestsAsync(query, true);
        }
        private IQueryable<ClearanceRequest> GetClearanceQuey(GetClearanceDataTableQuery query, bool isFinished)
        {
            var baseQuery = _context.ClearanceRequests
                                                    .Include(r => r.ClearanceReason)
                                                    .Include(r => r.Employee)
                                                    .Include(r => r.StepApprovalGroup)
                                                    .Include(r => r.StepApprovalGroup.ApprovalGroups)
                                                    .Where(r => r.IsFinished == isFinished && !r.IsCanceled)
                                                    .AsNoTracking();

            if (query.GroupId > 0)
            {
                baseQuery = baseQuery.Where(r => r.StepApprovalGroup.ApprovalGroups
                                                    .Any(x => x.ApprovalGroupId == query.GroupId && x.IsApproved == false));
            }

            return baseQuery;
        }

        public async Task<ResultDto<ClearanceRequestsDto>> GetRequestsAsync(GetClearanceDataTableQuery query, bool isFinished)
        {
            IQueryable<ClearanceRequest> requests = GetClearanceQuey(query, isFinished);

            // Apply Group Filter
            requests = ApplyGroupFilter(requests, query);

            // Apply Permission Filter if needed
            if (query.GroupId > (int)ApprovalGroups.SecondManager)
            {
                requests = ApplyPermissionFilter(requests, query.HrId, query.GroupId);
            }

            // Apply Sorting
            requests = ApplySorting(requests, query);

            // Count Total Records
            int totalRecords = await requests.CountAsync();

            if (totalRecords == 0)
            {
                return new ResultDto<ClearanceRequestsDto>
                {
                    TotalRecords = 0,
                    Success = true
                };
            }

            // Apply Pagination and Select DTO
            var data = await ApplyPaginationAndProjection(requests, query);

            return new ResultDto<ClearanceRequestsDto>
            {
                TotalRecords = totalRecords,
                Data = data,
                Success = true
            };
        }

        public async Task<ResultDto<ClearanceRequestsDto>> GetCanceledRequestsAsync(GetClearanceDataTableQuery query)
        {

            var requests = _context.ClearanceRequests
                                                   .Include(r => r.ClearanceReason)
                                                   .Include(r => r.Employee)
                                                   .Include(r => r.StepApprovalGroup)
                                                   .Include(r => r.StepApprovalGroup.ApprovalGroups)
                                                   .Where(r => r.IsCanceled)
                                                   .AsNoTracking();

            // Apply Group Filter
            requests = ApplyGroupFilter(requests, query);

            // Apply Sorting
            requests = ApplySorting(requests, query);

            // Count Total Records
            int totalRecords = await requests.CountAsync();

            if (totalRecords == 0)
            {
                return new ResultDto<ClearanceRequestsDto>
                {
                    TotalRecords = 0,
                    Success = true
                };
            }

            // Apply Pagination and Select DTO
            var data = await ApplyPaginationAndProjection(requests, query);

            return new ResultDto<ClearanceRequestsDto>
            {
                TotalRecords = totalRecords,
                Data = data,
                Success = true
            };
        }

        private IQueryable<ClearanceRequest> ApplyGroupFilter(IQueryable<ClearanceRequest> requests, GetClearanceDataTableQuery query)
        {
            if (!string.IsNullOrEmpty(query.Filter))
            {
                string filter = query.Filter.Trim();
                requests = requests.Where(x =>
                    x.ResigneeName.Contains(filter) ||
                    x.ResigneeHrId.Contains(filter) ||
                    x.CreatedBy.Contains(filter) ||
                    x.Employee.NationalId.Contains(filter) ||
                    x.ClearanceReason.Reason.Contains(filter));
            }

            return query.GroupId switch
            {
                (int)ApprovalGroups.DirectManager => requests.Where(c => c.DirectManagerHrid == query.HrId),
                (int)ApprovalGroups.SecondManager => requests.Where(c => c.SecondManagerHrId == query.HrId),
                _ => requests
            };
        }
        private IQueryable<ClearanceRequest> ApplyPermissionFilter(IQueryable<ClearanceRequest> requests, string employeeHrId, int? groupId)
        {
            var permissions = _context.ApprovalGroupEmployees.Where(a => a.Employee.HrId == employeeHrId && a.ApprovalGroupId == groupId && a.IsActive)
                                                .Select(a => new approvalsgroupdto
                                                {
                                                    MajorAreaId = a.MajourAreaId,
                                                    CompanyId = a.CompanyId,
                                                }).AsNoTracking();

            return requests.Where(r => permissions.Any(p =>
                 p.CompanyId == r.Employee.CompanyId &&
                 p.MajorAreaId == r.Employee.MajourAreaId));

        }
        private IQueryable<ClearanceRequest> ApplySorting(IQueryable<ClearanceRequest> requests, GetClearanceDataTableQuery query)
        {
            if (!string.IsNullOrEmpty(query.SortField))
            {
                query.SortField = query.SortField.Trim().ToLower().Replace(" ","");

                bool isAscending = query.SortType?.ToLower() == "asc";
                try
                {
                    switch (query.SortField)
                    {
                        case "hrid":
                            requests = isAscending ? requests.OrderBy(c => c.ResigneeHrId) : requests.OrderByDescending(c => c.ResigneeHrId);
                            break;
                        case "name":
                            requests = isAscending ? requests.OrderBy(c => c.ResigneeName) : requests.OrderByDescending(c => c.ResigneeName);
                            break;
                        case "nationalid":
                            requests = isAscending ? requests.OrderBy(c => c.Employee.NationalId) : requests.OrderByDescending(c => c.Employee.NationalId);
                            break;
                        case "company":
                            requests = isAscending ? requests.OrderBy(c => c.CompanyName) : requests.OrderByDescending(c => c.CompanyName);
                            break;
                        case "department":
                            requests = isAscending ? requests.OrderBy(c => c.Employee.Department.Name) : requests.OrderByDescending(c => c.Employee.Department.Name);
                            break;
                        case "reason":
                            requests = isAscending ? requests.OrderBy(c => c.ClearanceReason.Reason) : requests.OrderByDescending(c => c.ClearanceReason.Reason);
                            break;
                        case "lastworkingdaydate":
                            requests = isAscending ? requests.OrderBy(c => c.LastWorkingDayDate) : requests.OrderByDescending(c => c.LastWorkingDayDate);
                            break;
                        case "currentstepname":
                            requests = isAscending ? requests.OrderBy(c => c.StepApprovalGroup.Name) : requests.OrderByDescending(c => c.StepApprovalGroup.Name);
                            break;
                        default:
                            requests = isAscending ? requests.OrderBy(c => c.Id) : requests.OrderByDescending(c => c.Id);
                            break;
                    }
                   /*
                   requests = isAscending
                        ? requests.OrderByDynamic(query.SortField)
                        : requests.OrderByDescendingDynamic(query.SortField);
                   */
                }
                catch
                {
                    requests = requests.OrderBy(c => c.Id);
                }
            }
            return requests;
        }
        private async Task<List<ClearanceRequestsDto>> ApplyPaginationAndProjection(IQueryable<ClearanceRequest> requests, GetClearanceDataTableQuery query)
        {
            return await requests.Skip((query.PageNumber - 1) * query.RawsNumber)
                                 .Take(query.RawsNumber)
                                 .Select(c => new ClearanceRequestsDto
                                 {
                                     Id = c.Id,
                                     HrId = c.ResigneeHrId,
                                     CurrentStepName = c.StepApprovalGroup.Name,
                                     Status = c.Status.ToString(),
                                     Reason = c.ClearanceReason.Reason,
                                     LastWorkingDayDate = c.LastWorkingDayDate.ToString("dd/MM/yyyy"),
                                     Name = c.ResigneeName,
                                     NationalID = c.Employee.NationalId,
                                     Department = c.Employee.Department.Name,
                                     Company = c.CompanyName,
                                     CurrentStepId = c.StepApprovalGroup.CurrentStepId
                                 }).ToListAsync();
        }


        #endregion


        public async Task<ResultDto<ClearanceRequestsDto>> GetPendingRequestsAsyncToDirect(GetClearanceDataTableQuery query)
        {

            var requests = _context.ClearanceRequests
                                                    .Include(r => r.ClearanceReason)
                                                    .Include(r => r.Employee)
                                                    .Include(r => r.StepApprovalGroup)
                                                    .Include(r => r.StepApprovalGroup.ApprovalGroups)
                                                    .Where(r => r.CreatedBy == query.HrId)
                                                    .Where(r => r.CreatedBy == query.HrId)
                                                    .AsNoTracking();
            // Apply Group Filter
            if (!string.IsNullOrEmpty(query.Filter))
            {
                string filter = query.Filter.Trim();
                requests = requests.Where(x =>
                    x.ResigneeName.Contains(filter) ||
                    x.ResigneeHrId.Contains(filter) ||
                    x.CreatedBy.Contains(filter) ||
                    x.Employee.NationalId.Contains(filter) ||
                    x.ClearanceReason.Reason.Contains(filter));
            }

            // Apply Sorting
            requests = ApplySorting(requests, query);

            // Count Total Records
            int totalRecords = await requests.CountAsync();

            if (totalRecords == 0)
            {
                return new ResultDto<ClearanceRequestsDto>
                {
                    TotalRecords = 0,
                    Success = true
                };
            }

            // Apply Pagination and Select DTO
            var data = await ApplyPaginationAndProjection(requests, query);

            return new ResultDto<ClearanceRequestsDto>
            {
                TotalRecords = totalRecords,
                Data = data,
                Success = true
            };
        }


        //Mira

        //public async Task<ResultDto<List<OverdueClearanceDto>>> GetOverdueClearancesAsync()
        //{
        //    var data = await QueryOverdueClearances()
        //        .ToListAsync();

        //    return ResultDto<List<OverdueClearanceDto>>.Success(data);
        //}

        //private IQueryable<OverdueClearanceDto> QueryOverdueClearances()
        //{
        //    return _context.ClearanceRequests
        //        .Where(cr => !cr.IsFinished && !cr.IsCanceled)
        //        .Select(cr => new
        //        {
        //            cr.Id,
        //            LatestHistory =_context.ClearanceHistories
        //                .Where(ch => ch.ClearanceRequestId == cr.Id)
        //                .OrderByDescending(ch => ch.ActionAt)
        //                .FirstOrDefault()
        //        })
        //        .Where(x => x.LatestHistory != null &&
        //            EF.Functions.DateDiffHour(
        //                x.LatestHistory.ActionAt,
        //                DateTime.UtcNow) >= 24)
        //        .Select(x => new OverdueClearanceDto
        //        {
        //            ClearanceRequestId = x.Id,
        //            HistoryId = x.LatestHistory.Id,
        //            ApproverUserId = x.LatestHistory.ActionBy.I
        //            ApproverEmail = x.LatestHistory.ActionBy.Email,
        //            LastActionAt = x.LatestHistory.ActionAt,
        //            ApprovalGroup = x.LatestHistory.ApprovalGroup,
        //            ActionType = x.LatestHistory.ActionType
        //        });
        //}

    }
}


    public static class QueryableExtensions
    {
        public static IQueryable<T> OrderByDynamic<T>(this IQueryable<T> source, string orderByProperty)
        {
            return source.OrderBy(e => EF.Property<object>(e, orderByProperty));
        }

        public static IQueryable<T> OrderByDescendingDynamic<T>(this IQueryable<T> source, string orderByProperty)
        {
            return source.OrderByDescending(e => EF.Property<object>(e, orderByProperty));
        }
    }


    public record approvalsgroupdto
    {
        public int? MajorAreaId { get; set; }
        public int? CompanyId { get; set; }
    }
    public enum ApprovalGroups
    {
        DirectManager = 1,
        SecondManager = 2,
        PeopleOperation = 150

    }
    #region Miraa Function 

    #endregion

}
