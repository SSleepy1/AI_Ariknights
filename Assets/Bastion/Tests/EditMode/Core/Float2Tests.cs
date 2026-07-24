using Bastion.Core.Math;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Core
{
    public sealed class Float2Tests
    {
        [Test]
        public void Distance_UsesEuclideanLength()
        {
            Assert.That(Float2.Distance(new Float2(0f, 0f), new Float2(3f, 4f)), Is.EqualTo(5f).Within(0.0001f));
        }

        [Test]
        public void Distance_LargeRepresentableResultDoesNotOverflow()
        {
            float distance = Float2.Distance(new Float2(float.MaxValue, 0f), new Float2(0f, 0f));

            Assert.That(float.IsInfinity(distance), Is.False);
            Assert.That(distance, Is.EqualTo(float.MaxValue));
        }

        [Test]
        public void Equality_UsesBothAxes()
        {
            Assert.That(new Float2(3f, 5f), Is.EqualTo(new Float2(3f, 5f)));
            Assert.That(new Float2(3f, 5f), Is.Not.EqualTo(new Float2(4f, 5f)));
            Assert.That(new Float2(3f, 5f), Is.Not.EqualTo(new Float2(3f, 4f)));
        }

        [Test]
        public void EqualValues_HaveEqualHashCodes()
        {
            var left = new Float2(3f, 5f);
            var right = new Float2(3f, 5f);

            Assert.That(left.GetHashCode(), Is.EqualTo(right.GetHashCode()));
        }
    }
}
