using Dapr.Workflow;
using BasicWorkflowSamples;

var builder = WebApplication.CreateBuilder(args);

// Workflows and activities are registered by the Dapr.Workflow source generator.
builder.Services.AddDaprWorkflow(_ => { });

// Dapr uses a random port for gRPC by default. If we don't know what that port
// is (because this app was started separate from dapr), then assume 50001.
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DAPR_GRPC_PORT")))
{
    Environment.SetEnvironmentVariable("DAPR_GRPC_PORT", "50001");
}

var app = builder.Build();

app.Run();
