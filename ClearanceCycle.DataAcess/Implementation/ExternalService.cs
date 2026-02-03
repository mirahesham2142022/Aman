
namespace ClearanceCycle.DataAcess.Implementation
{
    using System;
    using System.Net;
    using ClearanceCycle.Application.Dtos;
    using Microsoft.Extensions.Configuration;
    using Microsoft.IdentityModel.Tokens;
    using RestSharp;

    public class ExternalService : IExternalService
    {
        private readonly ExternalApilLogger _client;
        private readonly SystemRequestTokenDto _settings;
        private readonly RestClient _Authclient;


        public ExternalService(IOptions<SystemRequestTokenDto> settings, ExternalApilLogger client)
        {
            _client = client;
            _settings = settings.Value;
            _Authclient = new RestClient();


        }
        public async Task<string> GetRMSToken()
        {
            var credential = _settings.RetailApiSettings;
            string url = $"{credential.BaseUrl}/InActiveCashierLogin";

            var obj = new
            {
                userID = credential.Username,
                password = credential.Password
            };

            var respone = await _client.SendAsync<TokenSettingResponse>(url, HttpMethod.Post, obj);
            if (respone != null && respone.IsSuccess)
            {
                return respone.data.accessToken;
            }

            return null;

        }

        public async Task<string> GetPortalToken()
        {
            var credential = _settings.PortalSettings;
            string url = $"{credential.BaseUrl}/api/Auth/LoginByUserName";

            var obj = new
            {
                userName = credential.Username,
                password = credential.Password
            };
            var respone = await _client.SendAsync<TokenSettingResponse>(url, HttpMethod.Post, obj);
            if (respone != null && respone.IsSuccess)
            {
                return respone.token;
            }

            return null;

        }

        public async Task<bool> DeactivateEmployeeAmanCardAPI(string NationalId)
        {
            var credential = _settings.ExternalIntegration;
            string url = $"{credential.BaseUrl}/Card/DeactivateEmployeeAmanCard";

            var param = new { Lang = 1, NationalId = NationalId };
            var res = await _client.SendAsync<ResMsgRespones>(url, HttpMethod.Post, param);
            if (res.ResultID == 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public async Task<bool> DeactivateEmployeePortalAccounts(string hr_id)
        {
            var credential = _settings.PortalSettings;
            var token = await GetPortalToken();
            if (token == null)
            {
                return false;
            }
            string url = $"{credential.BaseUrl}/api/User/DeleteUser";
            var obj = new
            {
                userHrid = hr_id

            };
            var respone = await _client.SendAsync<TokenSettingResponse>(url, HttpMethod.Post, obj, token);

            if (respone != null && (respone.Message == "Success" || respone.IsSuccess || respone.Message.Trim() == "Error On Deleting User, UserHRID doesn't exist"))
            {
                return true;
            }
            return false;
        }
        public async Task<bool> DeactivateEmployeeBusinessAccount(string hr_id)
        {
            var token = await GetRMSToken();
            if (token == null)
            {
                return false;
            }
            var credential = _settings.RetailApiSettings;
            string url = $"{credential.BaseUrl}/UpdateCashierActivation";
            var obj = new
            {
                hrid = hr_id

            };
            var respone = await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, obj, token);

            if (/*response.IsSuccessful*/ respone != null /*&& respone.Message == "User Now InActive"*/)
            {
                return true;
            }


            return false;


        }
        // public async Task SendMails(EmailServiceDto emailService)
        // {
        //     var credential = _settings.MyAman;
        //     string url = $"{credential.BaseUrl}/AmanMail/api/Mail/ZohoSend";
        //     var obj = new
        //     {
        //         username = credential.Username,
        //         password = credential.Password,
        //         email = emailService.Email
        //     };
        //     await _client.SendAsync<string>(url, HttpMethod.Post, obj);
        //
        // }
        
        //new send mail
        public async Task SendMails(EmailServiceDto emailService)
        {
            //get token
            var credential = _settings.AmanMail;
            var token = await GetMailToken(credential);
            if (token == null) return;
            var url = $"{credential.BaseUrl}/AmanMail/SendMail";
            await _client.SendAsync<string>(url, HttpMethod.Post, emailService.Email, "Bearer "+token);
        }

        private async Task<string?> GetMailToken(ExternalRequestsDto credential)
        {
            var url = $"{credential.BaseUrl}/Auth/Account/Signin";
            var obj = new
            {
                username = credential.Username,
                password = credential.Password,
            };
            var response = await _client.SendAsync<MailTokenResponse>(url, HttpMethod.Post, obj);
            return response?.Data?.Token;
        }

        public async Task<bool> ActiveEmployeePortalAccount(string hr_id)
        {
            var response = new TokenSettingResponse();
            var credential = _settings.PortalSettings;
            var token = await GetPortalToken();
            if (token == null)
            {
                return false;
            }
            string url = $"{credential.BaseUrl}/api/User/ActivateUser";
            var obj = new
            {
                userHrid = hr_id

            };
            try
            {
                var respone = await _client.SendAsync<TokenSettingResponse>(url, HttpMethod.Post, obj, token);

                if (respone != null && respone.IsSuccess)
                {
                    return true;
                }

                return false;

            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to Active user in portal" + ex.Message);
            }
        }

        public async Task<ReponseDto> OpenTicketAsync(OpenTicketDto ticketDto)
        {
            try
            {

                var credential = _settings.MyAman;
                string url = $"{credential.BaseUrl}/TicketingNew/GenerateResignationTicket";
                var obj = new
                {
                    resigneeHrId = ticketDto.ResigneeHrID,
                    subject = ticketDto.Subject,
                    description = ticketDto.Description,
                };
                return await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, obj);
            }
            catch
            {
                return new ReponseDto
                {
                    Success = false,
                    Message = "Failed to open ticket"
                };
            }

        }
        public async Task<string> GetToken()
        {

            var credential = _settings.MyAman;
            var request = new RestRequest($"{credential.BaseUrl}/AuthB/api/auth/ExternalLogin", Method.Post);

            var obj = new
            {
                username = credential.Username,
                password = credential.Password
            };
            request.AddJsonBody(obj);
            var response = _Authclient.Execute(request);
            if (response != null && response.IsSuccessful && !response.Content.IsNullOrEmpty())
            {
                return "Bearer " + response.Content.Substring(1, response.Content.Length - 2);
            }
            return null;
        }
        public async Task SendSms(SmsDto model)
        {

            var credential = _settings.MyAman;
            string url = $"{credential.BaseUrl}/SMSBack/api/sms/SMESms";

            var token =await GetToken();
            token = token.Replace("\"", "");


          await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, model, token);

        }
        public async Task SendBulkSms(List<SmsDto> models)
        {

            var credential = _settings.MyAman;
            string url = $"{credential.BaseUrl}/SMSBack/api/sms/SMESms";

            var token =await GetToken();
            token = token.Replace("\"", "");

            foreach (var model in models)
            {
                await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, model, token);
            }
        }

        public async Task SendNotification(NotificationSR model)
        {

            var credential = _settings.MyAman;
            string url = $"{credential.BaseUrl}/Notification/api/Notification/SendNotification";

            var token = await GetToken();
            token = token.Replace("\"", "");

            await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, model, token);
        }
        public async Task SendBulkNotification(List<NotificationSR> models)
        {

            var credential = _settings.MyAman;
            string url = $"{credential.BaseUrl}/Notification/api/Notification/SendNotification";

            var token = await GetToken();
            token = token.Replace("\"", "");
            foreach (var model in models)
            {
                await _client.SendAsync<ReponseDto>(url, HttpMethod.Post, model, token);
            }
        }

        public async Task<ReponseDto> CheckonEmployee(string Hrid)
        {
            var credential = _settings.MyAman;
            string url = $"{credential.BaseUrl}/Investigation/api/Investigation/CheckInEmployee/{Hrid}";

          

           return await _client.SendAsync<ReponseDto>(url, HttpMethod.Get);

        }
    }
}
