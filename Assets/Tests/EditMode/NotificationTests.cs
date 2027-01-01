using NUnit.Framework;
using Undercooked.UI;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>The messages in the middle of the kitchen ("Pronto?", "Vai!", "Tempo Encerrado!").</summary>
    public class NotificationTests
    {
        // "Sair" during "Pronto?" opens the menu, which has no place for the "Vai!" that comes next.
        // In the browser an error here stops the whole game.
        [Test]
        public void MessageAfterLeavingThePhaseIsIgnored()
        {
            Assert.IsNull(Object.FindAnyObjectByType<NotificationUI>());

            var message = NotificationUI.DisplayCenterNotificationAsync("Vai!", Color.white);

            Assert.IsTrue(message.IsCompletedSuccessfully, message.Exception?.ToString());
        }
    }
}
