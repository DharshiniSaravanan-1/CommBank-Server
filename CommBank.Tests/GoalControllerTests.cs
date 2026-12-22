using CommBank.Controllers;
using CommBank.Services;
using CommBank.Models;
using CommBank.Tests.Fake;
using Microsoft.AspNetCore.Mvc;

namespace CommBank.Tests;

public class GoalControllerTests
{
    private readonly FakeCollections collections;

    public GoalControllerTests()
    {
        collections = new();
    }

    [Fact]
    public async Task GetAll()
    {
        // Arrange
        var goals = collections.GetGoals();
        var users = collections.GetUsers();
        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);
        GoalController controller = new(goalsService, usersService);

        // Act
        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;
        var result = await controller.Get();

        // Assert
        var index = 0;
        foreach (Goal goal in result)
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(goals[index].Id, goal.Id);
            Assert.Equal(goals[index].Name, goal.Name);
            index++;
        }
    }

    [Fact]
    public async Task Get()
    {
        // Arrange
        var goals = collections.GetGoals();
        var users = collections.GetUsers();
        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);
        GoalController controller = new(goalsService, usersService);

        // Act
        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;
        var result = await controller.Get(goals[0].Id!);

        // Assert
        Assert.IsAssignableFrom<Goal>(result.Value);
        Assert.Equal(goals[0], result.Value);
        Assert.NotEqual(goals[1], result.Value);
    }

    [Fact]
    public async Task GetForUser_ReturnsOnlyRequestedUsersGoals()
    {
        // Arrange
        const string userId = "111111111111111111111111";
        const string otherUserId = "222222222222222222222222";
        var goals = new List<Goal>
        {
            new() { Id = "1", UserId = userId, Name = "House", Icon = "🏠" },
            new() { Id = "2", UserId = otherUserId, Name = "Car" },
            new() { Id = "3", UserId = userId, Name = "Holiday", Icon = "🏖️" }
        };
        var goalsService = new RecordingGoalsService(goals);
        var users = collections.GetUsers();
        var controller = new GoalController(goalsService, new FakeUsersService(users, users[0]));

        // Act
        var result = await controller.GetForUser(userId);

        // Assert
        Assert.Equal(userId, goalsService.RequestedUserId);
        Assert.NotNull(result);
        Assert.Equal(2, result!.Count);
        Assert.All(result, goal =>
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(userId, goal.UserId);
        });
        Assert.Equal(new[] { "1", "3" }, result.Select(goal => goal.Id));
        Assert.Equal("🏠", result[0].Icon);
    }

    [Fact]
    public async Task GetForUser_WithNoMatchingGoals_ReturnsEmptyList()
    {
        // Arrange
        const string userId = "333333333333333333333333";
        var goalsService = new RecordingGoalsService(new List<Goal>
        {
            new() { Id = "1", UserId = "111111111111111111111111" }
        });
        var users = collections.GetUsers();
        var controller = new GoalController(goalsService, new FakeUsersService(users, users[0]));

        // Act
        var result = await controller.GetForUser(userId);

        // Assert
        Assert.Equal(userId, goalsService.RequestedUserId);
        Assert.NotNull(result);
        Assert.Empty(result!);
    }

    [Fact]
    public async Task GetForUser_WhenServiceReturnsNull_ReturnsNull()
    {
        // Arrange
        var goalsService = new RecordingGoalsService(null);
        var users = collections.GetUsers();
        var controller = new GoalController(goalsService, new FakeUsersService(users, users[0]));

        // Act
        var result = await controller.GetForUser("111111111111111111111111");

        // Assert
        Assert.Null(result);
        Assert.Equal("111111111111111111111111", goalsService.RequestedUserId);
    }

    // Records the ID passed by the controller without using a database.
    private sealed class RecordingGoalsService : IGoalsService
    {
        private readonly List<Goal>? _goals;
        public string? RequestedUserId { get; private set; }

        public RecordingGoalsService(List<Goal>? goals) => _goals = goals;

        public Task<List<Goal>?> GetForUserAsync(string id)
        {
            RequestedUserId = id;
            return Task.FromResult(_goals?.Where(goal => goal.UserId == id).ToList());
        }

        public Task<List<Goal>> GetAsync() => throw new NotSupportedException();
        public Task<Goal?> GetAsync(string id) => throw new NotSupportedException();
        public Task CreateAsync(Goal goal) => throw new NotSupportedException();
        public Task UpdateAsync(string id, Goal goal) => throw new NotSupportedException();
        public Task RemoveAsync(string id) => throw new NotSupportedException();
    }
}
