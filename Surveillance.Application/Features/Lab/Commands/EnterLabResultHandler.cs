using MediatR;
using Surveillance.Application.Interfaces.Repositories;
using Surveillance.Application.Interfaces.Services;
using Surveillance.Domain.Enums;

namespace Surveillance.Application.Features.Lab.Commands
{
   

     public class EnterLabResultHandler
            : IRequestHandler<EnterLabResultCommand, bool>
        {
            private readonly IRepository _repository;
            private readonly INotificationService _notificationService;

            public EnterLabResultHandler(
                IRepository repository,
                INotificationService notificationService)
            {
                _repository = repository;
                _notificationService = notificationService;
            }

            public async Task<bool> Handle(
                EnterLabResultCommand request,
                CancellationToken cancellationToken)
            {
                var labResultId = await _repository.EnterLabResultAsync(
                    request.CaseRecordLabTestId,
                    request.ResultValue,
                    request.ResultStatus,
                    request.EnteredByUserId,
                    request.IsVerified,
                    request.VerifiedByUserId,
                    request.Remarks,
                    request.ReportPath);

                if (labResultId == null)
                    return false;

                var info = await _repository.GetLabResultNotificationDetailsAsync(
                    request.CaseRecordLabTestId);

                if (info == null)
                    return true;

                if (!request.IsVerified)
                {
                    await _notificationService.SendFacilityLabResultNotification(
                        info.CaseRecordId,
                        info.FacilityId,
                        NotificationType.LabResultPendingApproval,
                        labResultId.Value,
                        "MO");

                    return true;
                }

                if (request.ResultStatus == LabResultStatus.Positive)
                {
                    await _notificationService.SendFacilityLabResultNotification(
                        info.CaseRecordId,
                        info.FacilityId,
                        NotificationType.LabResultApproved,
                        labResultId.Value,
                        "MO");

                    await _notificationService.SendSurveillanceLabResultNotification(
                        info.CaseRecordId,
                        NotificationType.ConfirmedPositive,
                        labResultId.Value);
                }
                else if (request.ResultStatus == LabResultStatus.Negative)
                {
                    await _notificationService.SendFacilityLabResultNotification(
                        info.CaseRecordId,
                        info.FacilityId,
                        NotificationType.LabResultApproved,
                        labResultId.Value,
                        "MO");

                    await _notificationService.SendSurveillanceLabResultNotification(
                        info.CaseRecordId,
                        NotificationType.ConfirmedNegative,
                        labResultId.Value);
                }

                return true;
            }
        }
    }
