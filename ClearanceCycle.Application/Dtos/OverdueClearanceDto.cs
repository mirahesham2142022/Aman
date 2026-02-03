using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClearanceCycle.Application.Dtos
{
    public  class OverdueClearanceDto
    {
        public int ClearanceRequestId { get; set; }

        public int HistoryId { get; set; }

        public string ApproverUserId { get; set; }   // or int, depending on your User PK
        public string ApproverEmail { get; set; }

        public DateTime LastActionAt { get; set; }

        public string ApprovalGroup { get; set; }
        public string ActionType { get; set; }
    }
}
