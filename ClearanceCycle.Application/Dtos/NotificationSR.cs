using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClearanceCycle.Application.Dtos
{
    public class NotificationSR
    {
        public int GroupId { get; set; }
        public string HrId { get; set; }
        public string MgrHrId { get; set; }
        public int NotificationLinksId { get; set; }
        public int SystemId { get; set; }
        public string Message { get; set; }
        public int EntryId { get; set; }
        public int? FilterGroupId { get; set; }

    }
}

