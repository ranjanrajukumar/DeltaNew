using SchoolERP.Contracts.DTOs.Common;
using SchoolERP.Domain.Common;

namespace SchoolERP.Application.Common.Helpers;

/// <summary>Copies a row's seven audit columns onto its response DTO.</summary>
public static class AuditColumns
{
    public static T WithAudit<T>(this T dto, AuditableEntity row) where T : AuditedRowDto =>
        (T)((AuditedRowDto)dto with
        {
            Authadd = row.Authadd,
            Authedit = row.Authedit,
            Authdel = row.Authdel,
            Addondt = row.Addondt,
            Editondt = row.Editondt,
            Delondt = row.Delondt,
            Delstatus = row.Delstatus,
        });
}
