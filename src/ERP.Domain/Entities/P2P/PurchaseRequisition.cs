using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.P2P;

public class PurchaseRequisition : BaseEntity<int>
{
    public string RequisitionNumber { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public RequisitionStatus Status { get; private set; } = RequisitionStatus.Draft;
    public decimal TotalEstimatedCost { get; set; }

    public void SubmitForApproval()
    {
        if (Status != RequisitionStatus.Draft)
            throw new DomainException("Only draft requisitions can be submitted.", "INVALID_STATE_TRANSITION");

        Status = RequisitionStatus.PendingApproval;
    }

    public void Approve()
    {
        if (Status != RequisitionStatus.PendingApproval)
            throw new DomainException("Requisition must be pending approval.", "INVALID_STATE_TRANSITION");

        Status = RequisitionStatus.Approved;
    }

    public void ConvertToPO()
    {
        if (Status != RequisitionStatus.Approved)
            throw new DomainException("Only approved requisitions can be converted to Purchase Orders.", "INVALID_STATE_TRANSITION");

        Status = RequisitionStatus.ConvertedToPO;
    }
}
