// <copyright file="DingTalkNotificationProvider.cs" company="MaaAssistantArknights">
// Part of the MaaWpfGui project, maintained by the MaaAssistantArknights team (Maa Team)
// Copyright (C) 2021-2025 MaaAssistantArknights Contributors
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License v3.0 only as published by
// the Free Software Foundation, either version 3 of the License, or
// any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY
// </copyright>

#nullable enable
using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using MaaWpfGui.Services.Web;
using MaaWpfGui.ViewModels.UI;
using Serilog;

namespace MaaWpfGui.Services.Notification;

public class DingTalkNotificationProvider(IHttpService httpService) : IExternalNotificationProvider
{
    private readonly ILogger _logger = Log.ForContext<DingTalkNotificationProvider>();

    public async Task<bool> SendAsync(string title, string content)
    {
        var webhook = SettingsViewModel.ExternalNotificationSettings.DingTalkWebhook;
        var secret = SettingsViewModel.ExternalNotificationSettings.DingTalkSecret;

        if (string.IsNullOrEmpty(webhook) || string.IsNullOrEmpty(secret))
        {
            _logger.Warning("DingTalk failed to send: Webhook or secret is empty");
            return false;
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var stringToSign = $"{timestamp}\n{secret}";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign));
        var sign = Uri.EscapeDataString(Convert.ToBase64String(hashBytes));

        var signedWebhook = $"{webhook}{(webhook.Contains('?', StringComparison.Ordinal) ? '&' : '?')}timestamp={timestamp}&sign={sign}";

        var payload = new
        {
            msgtype = "text",
            text = new
            {
                content = $"{title}\n{content}"
            }
        };

        var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        var response = await httpService.PostAsync(new(signedWebhook), body);

        if (response == null)
        {
            _logger.Warning("DingTalk failed to send: response is null");
            return false;
        }

        try
        {
            response.EnsureSuccessStatusCode();
            _logger.Information("DingTalk sent successfully, response: " + response);
            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.Warning("DingTalk failed to send: " + ex.Message);
            return false;
        }
    }
}
