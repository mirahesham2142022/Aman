using ClearanceCycle.Application.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClearanceCycle.Application.Interfaces
{
    public interface IExternalService
    {
        Task<string> GetPortalToken();
        Task<string> GetToken();
        Task<bool> DeactivateEmployeePortalAccounts(string hr_id);
        Task<bool> DeactivateEmployeeAmanCardAPI(string NationalId);
        Task<string> GetRMSToken();
        Task<bool> DeactivateEmployeeBusinessAccount(string hr_id);
        Task SendMails(EmailServiceDto emailService);
        Task<bool> ActiveEmployeePortalAccount(string hr_id);
        Task<ReponseDto> OpenTicketAsync(OpenTicketDto ticketDto);
        Task<ReponseDto> CheckonEmployee(string Hrid);
        Task SendSms(SmsDto model);
        Task SendNotification(NotificationSR model);
        Task SendBulkSms(List<SmsDto> models);
        Task SendBulkNotification(List<NotificationSR> models);

    }
}
