using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClearanceCycle.Application.Dtos
{
    public class SmsDto
    {
         [Required]

            [RegularExpression("^01[0125][0-9]{8}$", ErrorMessage = "Invalid Mobile Number ex:01xxxxxxxxx")]
            public string mobileNumber { get; set; } // msisdn
            [Required]
            public string smsMsg { get; set; }
            public string campaignName { get; } = "Single_" + DateTime.Now.Year + "_" + DateTime.Now.Month + "_" + DateTime.Now.Day;
       
    }
}
