using System.Linq;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    [Category(Group.Scene)]
    public class GroupTests
    {
        /// <summary>A class without a group would run only before a commit, and nobody would notice.</summary>
        [Test]
        public void EveryTestClassBelongsToOneGroup()
        {
            foreach (var type in typeof(GroupTests).Assembly.GetTypes().Where(type => type.GetMethods().Any(method =>
                method.IsDefined(typeof(TestAttribute), false) || method.IsDefined(typeof(TestCaseAttribute), false) || method.IsDefined(typeof(TestCaseSourceAttribute), false))))
            {
                string[] groups = type.GetCustomAttributes(typeof(CategoryAttribute), false).Cast<CategoryAttribute>().Select(category => category.Name).ToArray();
                Assert.That(groups.Length, Is.EqualTo(1), type.Name);
                Assert.That(Group.All, Does.Contain(groups[0]), type.Name);
            }
        }
    }
}
