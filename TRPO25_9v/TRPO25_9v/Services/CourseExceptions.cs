namespace TRPO25_9v.Services
{
    public class CourseValidationException : Exception
    {
        public CourseValidationException(string message) : base(message)
        {
        }
    }

    public class CourseReadOnlyException : Exception
    {
        public CourseReadOnlyException(string message) : base(message)
        {
        }
    }

    public class CourseStorageException : Exception
    {
        public CourseStorageException(string message) : base(message)
        {
        }

        public CourseStorageException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
