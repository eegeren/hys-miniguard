namespace HysBackend.Services;

public static class BackendPaths
{
    public static string DataDirectory
    {
        get
        {
            string? railwayVolume = Environment.GetEnvironmentVariable("RAILWAY_VOLUME_MOUNT_PATH");
            if (!string.IsNullOrWhiteSpace(railwayVolume))
            {
                string path = Path.Combine(railwayVolume, "miniguard");
                Directory.CreateDirectory(path);
                return path;
            }

            string? configured = Environment.GetEnvironmentVariable("MINIGUARD_BACKEND_DATA_DIR");
            if (!string.IsNullOrWhiteSpace(configured))
            {
                Directory.CreateDirectory(configured);
                return configured;
            }

            string commonAppData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            if (string.IsNullOrWhiteSpace(commonAppData))
            {
                commonAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniGuard");
            }

            string root = Path.Combine(commonAppData, "MiniGuard", "Backend");
            Directory.CreateDirectory(root);
            return root;
        }
    }
}
