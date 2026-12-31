using System.Net.Http.Headers;
using System.Text;
using Thrivea.Ids;
using Thrivea.Internal;

namespace Thrivea.Services;

/// <summary><c>/v1/candidate_applications</c>.</summary>
public interface ICandidateApplicationService
{
    /// <summary>
    ///     Submits an application. The candidate is found by e-mail or created, the tags are added, the CV and the cover
    ///     letter are stored when given, and the hiring team is told. The same candidate and job again updates the application
    ///     already made and returns it, so a website that retries makes one. <see cref="CandidateApplication.Updated" /> says whether
    ///     anything changed.
    /// </summary>
    Task<CandidateApplication> CreateAsync(CandidateApplicationCreateOptions options, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="ICandidateApplicationService" />
public sealed class CandidateApplicationService : ThriveaService, ICandidateApplicationService
{
    private const string BasePath = "/v1/candidate_applications";

    internal CandidateApplicationService(ThriveaHttpTransport transport)
        : base(transport)
    {
    }

    /// <inheritdoc />
    public async Task<CandidateApplication> CreateAsync(CandidateApplicationCreateOptions options, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        TypeId.EnsurePrefix(options.JobOpeningId, ResourcePrefixes.JobOpening, nameof(options.JobOpeningId));

        if (options.Cv is null && options.CoverLetter is null)
        {
            return await Transport.PostJsonAsync<CandidateApplication>(BasePath, options, requestOptions, cancellationToken).ConfigureAwait(false);
        }

        // The form is built per attempt (an HttpContent cannot be sent twice), from bytes read once.
        var cv = options.Cv is null ? null : await options.Cv.ReadAsync(cancellationToken).ConfigureAwait(false);
        var coverLetter = options.CoverLetter is null ? null : await options.CoverLetter.ReadAsync(cancellationToken).ConfigureAwait(false);
        return await Transport.PostMultipartAsync<CandidateApplication>(BasePath, () => BuildForm(options, cv, coverLetter), requestOptions, cancellationToken).ConfigureAwait(false);
    }

    internal static MultipartFormDataContent BuildForm(CandidateApplicationCreateOptions options, byte[]? cv, byte[]? coverLetter)
    {
        var form = new MultipartFormDataContent();
        AddField(form, "job_opening_id", options.JobOpeningId);
        AddField(form, "first_name", options.FirstName);
        AddField(form, "last_name", options.LastName);
        AddField(form, "email", options.Email);
        AddField(form, "phone", options.Phone);
        AddField(form, "cover_note", options.CoverNote);
        AddField(form, "external_ref", options.ExternalRef);
        foreach (var tag in options.Tags)
        {
            AddField(form, "tags", tag);
        }

        AddFile(form, "cv", options.Cv, cv);
        AddFile(form, "cover_letter", options.CoverLetter, coverLetter);
        return form;
    }

    private static void AddFile(MultipartFormDataContent form, string name, FileUpload? upload, byte[]? content)
    {
        if (upload is null || content is null)
        {
            return;
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(upload.ContentType);
        form.Add(file, name, upload.FileName);
    }

    private static void AddField(MultipartFormDataContent form, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            form.Add(new StringContent(value!, Encoding.UTF8), name);
        }
    }
}
