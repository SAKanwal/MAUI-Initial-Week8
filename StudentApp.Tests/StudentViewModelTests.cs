
using Microsoft.Extensions.Logging;
using Moq;
using FluentAssertions;
using Week3_L1.Models;
using Week3_L1.Services;
using Week3_L1.ViewModels;
namespace Week3_L1.Tests;

public class StudentViewModelTests
{
    private (StudentViewModel vm, Mock<IStudentServices> mockService)
     BuildViewModel(string? dialogWillReturn)
    {
        // Fake service --- Add will call CreateStudentAsync on this
        var mockService = new Mock<IStudentServices>();

        // Fake dialog --- controls what the user "types"
        // Pass "John" to simulate typing, null to simulate Cancel
        var mockDialog = new Mock<IDialogService>();
        mockDialog
            .Setup(d => d.ShowPromptAsync(
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(dialogWillReturn);

        // Fake logger --- required by constructor, does nothing
        var mockLogger = new Mock<ILogger<StudentViewModel>>();

        var vm = new StudentViewModel(
            mockService.Object,
            mockLogger.Object,
            mockDialog.Object);

        return (vm, mockService);
    }
    [Fact]
    public async Task AddStudent_WhenNameEntered_ShouldCallCreateStudentAsync()
    {
        // Arrange
        // Build the ViewModel. The fake dialog will return "John",
        // simulating the user typing "John" and pressing OK.
        var (vm, mockService) = BuildViewModel(dialogWillReturn: "John");
        // Tell the fake service what to return when CreateStudentAsync
        // is called --- the ViewModel needs a Student object back.
        mockService
        .Setup(s => s.CreateStudentAsync("John"))
        .ReturnsAsync(new Student { StudentId = 99, StudentName = "John" });
        // Act
        // Execute the command exactly as the button binding would.
        vm.AddStudentCommand.Execute(null);
        // AddStudent is async void internally --- give it time to finish.
        await Task.Delay(300);
        // Assert
        // Verify the service was called exactly once with "John".
        // If Students.Clear() is missing or CreateStudentAsync was
        // never called, this line will fail with a clear message.
        mockService.Verify(
        s => s.CreateStudentAsync("John"),
        Times.Once);
    }
    [Fact]
    public async Task AddStudent_WhenUserCancels_ShouldNotCallCreateStudentAsync()
    {
        // ── Arrange ──────────────────────────────────────────────
        // null simulates the user pressing Cancel in the dialog.
        var (vm, mockService) = BuildViewModel(dialogWillReturn: null);

        // ── Act ───────────────────────────────────────────────────
        vm.AddStudentCommand.Execute(null);
        await Task.Delay(10);

        // ── Assert ────────────────────────────────────────────────
        // The service must never be touched when the user cancels.
        mockService.Verify(
            s => s.CreateStudentAsync(It.IsAny<string>()),
            Times.Never);
    }

    private (StudentViewModel vm, Mock<IStudentServices> mockService)BuildViewModelForSearch(List<Student> studentsToReturn)
    {
        // The service is the only fake that needs Setup here.
        // ApplyFilter calls SearchStudentsAsync --- we tell it
        // what to return regardless of what search text is passed.
        var mockService = new Mock<IStudentServices>();
        mockService
            .Setup(s => s.SearchStudentsAsync(It.IsAny<string>()))
            .ReturnsAsync(studentsToReturn);

        // Dialog and logger are required by the constructor
        // but ApplyFilter never calls them --- no Setup needed.
        var mockDialog = new Mock<IDialogService>();
        var mockLogger = new Mock<ILogger<StudentViewModel>>();

        // Build the real ViewModel with all three fakes injected.
        var vm = new StudentViewModel(
            mockService.Object,
            mockLogger.Object,
            mockDialog.Object);

        return (vm, mockService);
    }
    
[Fact]
    public async Task ApplyFilter_WhenSearchReturnsStudents_ShouldPopulateCollection()
    {
        // Arrange
        var fakeStudents = new List<Student>
    {
        new Student { StudentId = 1, StudentName = "John" },
        new Student { StudentId = 2, StudentName = "Alex"   },
        new Student { StudentId = 3, StudentName = "James" },
    };
        var (vm, _) = BuildViewModelForSearch(fakeStudents);

        // Act
        // Setting SearchText triggers ApplyFilter() inside the ViewModel.
        // ApplyFilter is async void internally --- Task.Delay gives it
        // time to finish before we check the result.
        vm.SearchText = "j";
        await Task.Delay(10);

        // Assert
        vm.Students.Should().HaveCount(3);
        vm.Students[0].StudentName.Should().Be("John");
        vm.Students[1].StudentName.Should().Be("Alex");
        vm.Students[2].StudentName.Should().Be("James");
    }
[Fact]
    public async Task ApplyFilter_WhenCalledTwice_ShouldNotDuplicateStudents()
    {
        // Arrange
        var fakeStudents = new List<Student>
    {
        new Student { StudentId = 1, StudentName = "John" },
        new Student { StudentId = 2, StudentName = "Alex"   },
    };
        var (vm, _) = BuildViewModelForSearch(fakeStudents);

        // Act --- two searches in sequence
        vm.SearchText = "j";
        await Task.Delay(10);
        vm.SearchText = "a";
        await Task.Delay(10);

        // Assert --- list must be REPLACED not appended
        vm.Students.Should().HaveCount(2,
            because: "each search must call Students.Clear() first");
    }
    // ── Helper for Edit tests ────────────────────────────────────
    private (StudentViewModel vm, Mock<IStudentServices> mockService)
        BuildViewModelForEdit(string? dialogWillReturn)
    {
        var mockService = new Mock<IStudentServices>();

        var mockDialog = new Mock<IDialogService>();
        mockDialog
            .Setup(d => d.ShowPromptAsync(
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(dialogWillReturn);

        var mockLogger = new Mock<ILogger<StudentViewModel>>();

        var vm = new StudentViewModel(
            mockService.Object,
            mockLogger.Object,
            mockDialog.Object);

        return (vm, mockService);
    }

    // ── Test 1 — valid name entered, service must be called ──────
    [Fact]
    public async Task EditStudent_WhenNewNameEntered_ShouldCallUpdateStudentAsync()
    {
        // Arrange
        var student = new Student { StudentId = 1, StudentName = "John" };
        var (vm, mockService) = BuildViewModelForEdit("John");
        mockService
            .Setup(s => s.UpdateStudentAsync(1, "John"))
            .ReturnsAsync(true);

        // Act
        vm.EditStudentCommand.Execute(student);
        await Task.Delay(10);

        // Assert
        mockService.Verify(s => s.UpdateStudentAsync(1, "John"), Times.Once);
    }

    // ── Test 2 — null student passed, nothing should happen ──────
    [Fact]
    public async Task EditStudent_WhenStudentIsNull_ShouldNotCallUpdateStudentAsync()
    {
        // Arrange
        var (vm, mockService) = BuildViewModelForEdit(null);

        // Act
        vm.EditStudentCommand.Execute(null);
        await Task.Delay(10);

        // Assert
        mockService.Verify(
            s => s.UpdateStudentAsync(It.IsAny<int>(), It.IsAny<string>()),
            Times.Never);
    }

    // ── Test 3 — user cancels, service must NOT be called ────────
    [Fact]
    public async Task EditStudent_WhenUserCancels_ShouldNotCallUpdateStudentAsync()
    {
        // Arrange
        var student = new Student { StudentId = 1, StudentName = "John" };
        var (vm, mockService) = BuildViewModelForEdit(null); // null = cancel

        // Act
        vm.EditStudentCommand.Execute(student);
        await Task.Delay(10);

        // Assert
        mockService.Verify(
            s => s.UpdateStudentAsync(It.IsAny<int>(), It.IsAny<string>()),
            Times.Never);
    }
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EditStudent_WhenNameIsInvalid_ShouldNotCallUpdateStudentAsync(
    string invalidName)
    {
        // Arrange
        // invalidName comes from the dialog — not the command
        var (vm, mockService) = BuildViewModelForEdit(invalidName);
        var student = new Student { StudentId = 1, StudentName = "John" };

        // Act
        vm.EditStudentCommand.Execute(student);
        await Task.Delay(10);

        // Assert
        mockService.Verify(
            s => s.UpdateStudentAsync(It.IsAny<int>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task AddStudent_WithRealService_ShouldCreateStudentInService()
    {
        // Arrange — real service, fake dialog only
        var realService = new StudentService();

        var mockDialog = new Mock<IDialogService>();
        mockDialog
            .Setup(d => d.ShowPromptAsync(
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync("Jene");

        var mockLogger = new Mock<ILogger<StudentViewModel>>();

        var vm = new StudentViewModel(
            realService,
            mockLogger.Object,
            mockDialog.Object);

        // Act
        vm.AddStudentCommand.Execute(null);
        await Task.Delay(300);

        // Assert — query the REAL service and check Jene is there
        var allStudents = await realService.SearchStudentsAsync("");
        allStudents.Should().HaveCount(5);
        allStudents.Should().Contain(s => s.StudentName == "Jene");
    }
}
