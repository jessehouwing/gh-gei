using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using OctoshiftCLI.Extensions;
using OctoshiftCLI.Services;
using Xunit;

namespace OctoshiftCLI.Tests.Octoshift.Services;

public class GitlabApiTests
{
    private readonly Mock<OctoLogger> _mockOctoLogger = TestHelpers.CreateMock<OctoLogger>();
    private readonly Mock<GitlabClient> _mockGitlabClient = TestHelpers.CreateMock<GitlabClient>();

    private readonly GitlabApi _sut;

    private const string GITLAB_SERVER_URL = "https://gitlab.contoso.com";

    public GitlabApiTests()
    {
        _sut = new GitlabApi(_mockGitlabClient.Object, GITLAB_SERVER_URL, _mockOctoLogger.Object);
    }

    [Fact]
    public async Task GetServerVersion_Returns_Server_Version()
    {
        var endpoint = $"{GITLAB_SERVER_URL}/api/v4/version";
        var version = "18.11.0-ee";

        var responsePayload = new
        {
            version,
            revision = "abc123",
            enterprise = true
        };

        _mockGitlabClient.Setup(x => x.GetAsync(endpoint)).ReturnsAsync(responsePayload.ToJson());

        var (actualVersion, enterprise) = await _sut.GetServerVersion();

        actualVersion.Should().Be(version);
        enterprise.Should().BeTrue();
    }

    [Fact]
    public async Task LogServerVersion_Logs_Version_With_Enterprise_Edition()
    {
        var endpoint = $"{GITLAB_SERVER_URL}/api/v4/version";
        var version = "18.11.0-ee";

        var responsePayload = new
        {
            version,
            revision = "abc123",
            enterprise = true
        };

        _mockGitlabClient.Setup(x => x.GetAsync(endpoint)).ReturnsAsync(responsePayload.ToJson());

        await _sut.LogServerVersion();

        _mockOctoLogger.Verify(m => m.LogInformation($"GitLab version: {version} (Enterprise Edition)"), Times.Once);
    }

    [Fact]
    public async Task LogServerVersion_Logs_Version_With_Community_Edition()
    {
        var endpoint = $"{GITLAB_SERVER_URL}/api/v4/version";
        var version = "18.11.0";

        var responsePayload = new
        {
            version,
            revision = "abc123",
            enterprise = false
        };

        _mockGitlabClient.Setup(x => x.GetAsync(endpoint)).ReturnsAsync(responsePayload.ToJson());

        await _sut.LogServerVersion();

        _mockOctoLogger.Verify(m => m.LogInformation($"GitLab version: {version} (Community Edition)"), Times.Once);
    }

    [Fact]
    public async Task StartExport_Posts_Empty_Body_By_Default()
    {
        var groupPath = "my-group";
        var projectPath = "my-project";
        var endpoint = $"{GITLAB_SERVER_URL}/api/v4/projects/my-group%2Fmy-project/export";
        var responsePayload = new { message = "202 Accepted" };

        object capturedBody = null;
        _mockGitlabClient
            .Setup(x => x.PostAsync(endpoint, It.IsAny<object>()))
            .Callback<string, object>((_, body) => capturedBody = body)
            .ReturnsAsync(responsePayload.ToJson());

        var result = await _sut.StartExport(groupPath, projectPath);

        result.Should().Be("202 Accepted");
        capturedBody.ToJson().Should().Be("{}");
    }

    [Fact]
    public async Task StartExport_Excludes_Lfs_Objects_When_Requested()
    {
        var groupPath = "my-group";
        var projectPath = "my-project";
        var endpoint = $"{GITLAB_SERVER_URL}/api/v4/projects/my-group%2Fmy-project/export";
        var responsePayload = new { message = "202 Accepted" };

        object capturedBody = null;
        _mockGitlabClient
            .Setup(x => x.PostAsync(endpoint, It.IsAny<object>()))
            .Callback<string, object>((_, body) => capturedBody = body)
            .ReturnsAsync(responsePayload.ToJson());

        var result = await _sut.StartExport(groupPath, projectPath, excludeLfsObjects: true);

        result.Should().Be("202 Accepted");
        capturedBody.ToJson().Should().Be("{\"excluded_relations\":[\"lfs_objects\"]}");
    }
}
