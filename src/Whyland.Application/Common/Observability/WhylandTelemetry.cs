using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Whyland.Application.Common.Observability;

/// <summary>The names the application's telemetry is published under, and the meters and activity sources behind them.</summary>
public static class WhylandTelemetry
{
    /// <summary>Name of the meter carrying the business counters.</summary>
    public const string MeterName = "Whyland";

    /// <summary>Name of the activity source covering sign-in, registration and password flows.</summary>
    public const string AuthSourceName = "Whyland.Auth";

    /// <summary>Name of the activity source reserved for order and payment operations.</summary>
    public const string PaymentSourceName = "Whyland.Payments";

    /// <summary>Spans of the authentication and account flows.</summary>
    public static readonly ActivitySource Auth = new(AuthSourceName, "1.0.0");

    /// <summary>Spans of the commerce flows; emitted by the order and payment handlers once they exist.</summary>
    public static readonly ActivitySource Payments = new(PaymentSourceName, "1.0.0");

    /// <summary>The meter every instrument below belongs to; keep it alive for the process lifetime.</summary>
    private static readonly Meter Meter = new(MeterName, "1.0.0");

    private static readonly Counter<long> RegistrationCounter = Meter.CreateCounter<long>(
        "whyland.registrations",
        unit: "{registration}",
        description: "Accounts created through the public registration flow.");

    private static readonly Counter<long> LoginCounter = Meter.CreateCounter<long>(
        "whyland.logins",
        unit: "{login}",
        description: "Successful sign-ins, labelled by the method that was used.");

    private static readonly Counter<long> CourseViewCounter = Meter.CreateCounter<long>(
        "whyland.course.views",
        unit: "{view}",
        description: "Views of a public course page.");

    private static readonly Counter<long> PurchaseCounter = Meter.CreateCounter<long>(
        "whyland.purchases",
        unit: "{order}",
        description: "Orders placed for a course.");

    private static readonly Counter<long> PaymentSucceededCounter = Meter.CreateCounter<long>(
        "whyland.payments.succeeded",
        unit: "{payment}",
        description: "Payments the gateway confirmed.");

    private static readonly Counter<long> PaymentFailedCounter = Meter.CreateCounter<long>(
        "whyland.payments.failed",
        unit: "{payment}",
        description: "Payments that failed or were abandoned.");

    private static readonly Counter<long> SlowOperationCounter = Meter.CreateCounter<long>(
        "whyland.slow.operations",
        unit: "{operation}",
        description: "Operations that crossed their configured slow threshold.");

    /// <summary>Records a completed registration.</summary>
    public static void RegistrationCompleted() => RegistrationCounter.Add(1);

    /// <summary>Records a successful sign-in.</summary>
    /// <param name="method">How the visitor signed in: <c>otp</c>, <c>password</c> or <c>google</c>.</param>
    public static void LoginSucceeded(string method) =>
        LoginCounter.Add(1, new KeyValuePair<string, object?>("method", method));

    /// <summary>Records that a public course page was opened.</summary>
    public static void CourseViewed() => CourseViewCounter.Add(1);

    /// <summary>Records that an order was placed.</summary>
    public static void PurchaseCompleted() => PurchaseCounter.Add(1);

    /// <summary>Records a payment the gateway accepted.</summary>
    /// <param name="method">The payment method the visitor chose.</param>
    public static void PaymentSucceeded(string method) =>
        PaymentSucceededCounter.Add(1, new KeyValuePair<string, object?>("method", method));

    /// <summary>Records a payment that did not go through.</summary>
    /// <param name="method">The payment method the visitor chose.</param>
    public static void PaymentFailed(string method) =>
        PaymentFailedCounter.Add(1, new KeyValuePair<string, object?>("method", method));

    /// <summary>Records an operation that took longer than the configured threshold, so slow HTTP requests, handlers, database queries and external calls are countable as well as visible in logs.</summary>
    /// <param name="operation">Bounded identifier of the operation (route template, handler, SQL verb+table, or external host).</param>
    /// <param name="source">Where it was measured: <c>http</c>, <c>handler</c>, <c>database</c> or <c>external</c>.</param>
    public static void SlowOperation(string operation, string source) =>
        SlowOperationCounter.Add(
            1,
            new KeyValuePair<string, object?>("operation", operation),
            new KeyValuePair<string, object?>("source", source));
}
