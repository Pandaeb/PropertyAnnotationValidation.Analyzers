using System.Resources;

namespace PropertyAnnotationValidation.Analyzers
{
    internal class Resources
    {
        private static readonly ResourceManager _resourceManager = new ResourceManager(
            "PropertyAnnotationValidation.Analyzers.Resources", 
            typeof(Resources).Assembly);

        public static ResourceManager ResourceManager => _resourceManager;

        public static string AnalyzerTitle => GetString("AnalyzerTitle");
        public static string AnalyzerMessageFormat => GetString("AnalyzerMessageFormat");
        public static string AnalyzerDescription => GetString("AnalyzerDescription");
        public static string NullAssignmentTitle => GetString("NullAssignmentTitle");
        public static string NullAssignmentMessageFormat => GetString("NullAssignmentMessageFormat");
        public static string NullAssignmentDescription => GetString("NullAssignmentDescription");

        private static string GetString(string name)
        {
            return _resourceManager.GetString(name) ?? name;
        }
    }
}
