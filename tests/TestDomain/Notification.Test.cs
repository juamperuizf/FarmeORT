using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]
public class NotificationTests
{
    [TestMethod]
    public void Should_HaveNoErrors_When_NotificationIsCreated()
    {
        var notification = new Notification();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(0, notification.Errors.Count);
    }

    [TestMethod]
    public void Should_HaveErrors_When_ErrorIsAdded()
    {
        var notification = new Notification();

        notification.AddError("El nombre no puede ser nulo ni vacío.");

        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El nombre no puede ser nulo ni vacío.", notification.Errors[0].Message);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_AccumulateErrors_When_MultipleErrorsAreAdded()
    {
        var notification = new Notification();

        notification.AddError("El nombre no puede ser nulo ni vacío.");
        notification.AddError("El correo electrónico no tiene un formato válido.");

        Assert.AreEqual(2, notification.Errors.Count);
    }

    [TestMethod]
    public void Should_AddAllErrorsFromOther_When_NotificationIsMerged()
    {
        var notification = new Notification();
        notification.AddError("Password is too short.");
        var other = new Notification();
        other.AddError("El correo electrónico ya está registrado.", NotificationErrorKind.Conflict);

        notification.Merge(other);

        Assert.AreEqual(2, notification.Errors.Count);
        Assert.IsTrue(notification.Errors.Any(error => error.Message == "Password is too short."));
        Assert.IsTrue(notification.Errors.Any(error => error.Message == "El correo electrónico ya está registrado."
            && error.Kind == NotificationErrorKind.Conflict));
    }
}
