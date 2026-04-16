# EmailExtractorConsole

A .NET console application that connects securely to Gmail using IMAP, reads email messages from a configured folder, and moves processed messages to destination or failed folders.

## Features

- Connects to Gmail IMAP securely over SSL/TLS
- Supports Gmail OAuth2 authentication and App Password fallback
- Reads the latest 10 emails from a configured source folder
- Displays sender, recipients, subject, body, and date received
- Handles plain text and HTML email bodies
- Moves successful messages to a destination folder
- Moves failed messages to a failed folder
- Polls every 5 minutes for new messages

## Configuration

Update `appsettings.json` before running the app.

Example:

```json
{
  "EmailAddress": "user@gmail.com",
  "ImapHost": "imap.gmail.com",
  "ImapPort": 993,
  "AuthenticationMode": "OAuth2",
  "ClientId": "<YOUR_OAUTH_CLIENT_ID>",
  "ClientSecret": "<YOUR_OAUTH_CLIENT_SECRET>",
  "RefreshToken": "<YOUR_REFRESH_TOKEN>",
  "AppPassword": "<YOUR_APP_PASSWORD>",
  "SourceFolder": "INBOX",
  "DestinationFolder": "Processed",
  "FailedFolder": "Failed",
  "PollIntervalMinutes": 5,
  "MaxEmails": 10
}
```

### Authentication

- `AuthenticationMode`: use `OAuth2` for Gmail OAuth2 authentication.
- `ClientId`, `ClientSecret`, `RefreshToken`: required for OAuth2.
- `AppPassword`: required if `AuthenticationMode` is not `OAuth2`, and used as fallback when OAuth2 fails.

## NuGet package

This project uses the `MailKit` package.

Install the package with:

```bash
cd /home/cheirmadurai/Projects/dotnet
dotnet add EmailExtractorConsole/EmailExtractorConsole.csproj package MailKit --version 4.1.0
```

## Build and run

### VS Code

1. Open the `dotnet` workspace in VS Code.
2. Update `EmailExtractorConsole/appsettings.json` with your Gmail settings.
3. Open a terminal and run:

```bash
cd /home/cheirmadurai/Projects/dotnet
dotnet restore EmailExtractorConsole/EmailExtractorConsole.csproj
dotnet run --project EmailExtractorConsole/EmailExtractorConsole.csproj
```

### Visual Studio

1. Open the solution or the `EmailExtractorConsole` project.
2. Set `EmailExtractorConsole` as the startup project.
3. Update `EmailExtractorConsole/appsettings.json`.
4. Build and run the project.

## Notes

- The application logs errors to the console and continues polling after each cycle.
- If Gmail OAuth2 fails and `AppPassword` is configured, the app will attempt App Password authentication.
- The app creates destination or failed folders if they do not already exist.
- The solution builds successfully using .NET 10.
