using System.Linq;
using Game.Domain.Interfaces;
using NUnit.Framework;

namespace Game.Tests.TransitionService
{
    public class TransitionContractTests
    {
        [Test]
        public void ITransitionService_ExposesExactlyFiveMembers()
        {
            var contract = typeof(ITransitionService);
            // GetMethods() also returns the add_/remove_ accessors of the events, so filter them out.
            var methods = contract.GetMethods().Where(method => !method.IsSpecialName).ToArray();
            var events = contract.GetEvents();
            Assert.That(methods.Length, Is.EqualTo(2));
            Assert.That(events.Length, Is.EqualTo(3));
            Assert.That(methods.Length + events.Length, Is.EqualTo(5));
        }
    }
}
