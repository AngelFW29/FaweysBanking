namespace FaweysBankingApp.Unit.Tests.Common
{
    internal static class TestObjectExtensions
    {
        public static T WithValue<T>(this T target, string propertyName, object? value) where T : class
        {
            typeof(T).GetProperty(propertyName)!.SetValue(target, value);
            return target;
        }
    }
}