using Microsoft.Extensions.Logging;
using Soenneker.Alerter.Util.Abstract;
using Soenneker.Extensions.ValueTask;
using Soenneker.MsTeams.Util.Abstract;
using Soenneker.Email.Support.Abstract;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Alerter.Util;

/// <inheritdoc cref="IAlerter"/>
public sealed class Alerter : IAlerter
{
    private const string _template = "{Level} alert: {Message}";
    private static readonly Action<ILogger, LogLevel, string, Exception?> _error =
        LoggerMessage.Define<LogLevel, string>(LogLevel.Error, default, _template);
    private static readonly Action<ILogger, LogLevel, string, Exception?> _notification =
        LoggerMessage.Define<LogLevel, string>(LogLevel.Information, default, _template);

    private readonly ILogger<Alerter> _logger;
    private readonly IMsTeamsUtil _msTeamsUtil;
    private readonly IEmailSupportUtil _emailSupportUtil;

    public Alerter(ILogger<Alerter> logger, IMsTeamsUtil msTeamsUtil, IEmailSupportUtil emailSupportUtil)
    {
        _logger = logger;
        _msTeamsUtil = msTeamsUtil;
        _emailSupportUtil = emailSupportUtil;
    }

    public ValueTask Error(string subject, string message, string channel = "Errors", bool includeEmail = false,
        CancellationToken cancellationToken = default) =>
        Send(subject, message, LogLevel.Error, channel, includeEmail, cancellationToken);

    public ValueTask Notify(string subject, string message, string channel = "Notifications", bool includeEmail = false,
        CancellationToken cancellationToken = default) =>
        Send(subject, message, LogLevel.Information, channel, includeEmail, cancellationToken);

    public async ValueTask Send(string subject, string message, LogLevel level = LogLevel.Error, string channel = "Errors", bool includeEmail = false,
        CancellationToken cancellationToken = default)
    {
        if (level == LogLevel.Error)
            _error(_logger, level, message, null);
        else if (level == LogLevel.Information)
            _notification(_logger, level, message, null);
        else if (_logger.IsEnabled(level))
            _logger.Log(level, _template, level, message);

        await _msTeamsUtil.SendMessage(subject, channel, message, cancellationToken: cancellationToken).NoSync();

        if (includeEmail)
        {
            await _emailSupportUtil.Send(subject, message, cancellationToken: cancellationToken).NoSync();
        }
    }
}