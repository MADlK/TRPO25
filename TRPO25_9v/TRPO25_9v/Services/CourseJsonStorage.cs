using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using TRPO25_9v.Models;

namespace TRPO25_9v.Services
{
    public sealed class CourseJsonStorage
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        public CourseJsonStorage(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Не задан путь к файлу данных.", nameof(filePath));

            FilePath = filePath;
        }

        public string FilePath { get; }

        public List<CourseSection> Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    throw new CourseStorageException("Файл данных не найден: " + FilePath);

                string json = File.ReadAllText(FilePath, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(json))
                    throw new CourseStorageException("Файл данных пуст.");

                using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });

                JsonElement rootElement = document.RootElement;

                if (rootElement.ValueKind != JsonValueKind.Object)
                    throw new CourseStorageException("Файл данных должен содержать JSON-объект.");

                if (TryGetProperty(rootElement, "courses", out JsonElement coursesElement))
                {
                    if (coursesElement.ValueKind != JsonValueKind.Array)
                        throw new CourseStorageException("Поле \"courses\" должно быть массивом курсов.");

                    var courses = new List<CourseSection>();

                    foreach (JsonElement courseElement in coursesElement.EnumerateArray())
                    {
                        if (courseElement.ValueKind != JsonValueKind.Object)
                            throw new CourseStorageException("Описание курса в файле данных должно быть объектом.");

                        CourseItemDto? dto = courseElement.Deserialize<CourseItemDto>(Options);
                        courses.Add(CreateCourse(dto));
                    }

                    if (courses.Count == 0)
                        throw new CourseStorageException("В файле данных нет ни одного курса.");

                    return courses;
                }

                CourseItemDto? legacyDto = rootElement.Deserialize<CourseItemDto>(Options);

                if (legacyDto == null)
                    throw new CourseStorageException("Файл данных пуст или имеет неверный формат.");

                if (!string.IsNullOrWhiteSpace(legacyDto.Type) &&
                    !string.Equals(legacyDto.Type, "section", StringComparison.OrdinalIgnoreCase))
                {
                    throw new CourseStorageException(
                        "Корневой элемент файла должен быть разделом (type = \"section\").");
                }

                string legacyTitle = string.IsNullOrWhiteSpace(legacyDto.Title)
                    ? "Учебный курс"
                    : legacyDto.Title.Trim();

                var legacyCourse = new CourseSection(legacyTitle);
                FillChildren(legacyCourse, legacyDto.Children);
                return new List<CourseSection> { legacyCourse };
            }
            catch (CourseStorageException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new CourseStorageException("Файл данных повреждён: " + ex.Message, ex);
            }
            catch (IOException ex)
            {
                throw new CourseStorageException("Не удалось прочитать файл данных: " + ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CourseStorageException("Не удалось прочитать файл данных: " + ex.Message, ex);
            }
        }

        public void Save(IReadOnlyList<CourseSection> courses)
        {
            if (courses == null)
                throw new ArgumentNullException(nameof(courses));

            if (courses.Count == 0)
                throw new CourseStorageException("Нельзя сохранить пустой список курсов.");

            string tempPath = FilePath + ".tmp";

            try
            {
                string? directory = Path.GetDirectoryName(FilePath);

                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                var library = new CourseLibraryDto
                {
                    Courses = courses.Select(ToDto).ToList()
                };

                string json = JsonSerializer.Serialize(library, Options);
                File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                File.Move(tempPath, FilePath, overwrite: true);
            }
            catch (IOException ex)
            {
                TryDelete(tempPath);
                throw new CourseStorageException("Не удалось сохранить данные курса: " + ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                TryDelete(tempPath);
                throw new CourseStorageException("Не удалось сохранить данные курса: " + ex.Message, ex);
            }
            catch (JsonException ex)
            {
                TryDelete(tempPath);
                throw new CourseStorageException("Не удалось сохранить данные курса: " + ex.Message, ex);
            }
            catch (NotSupportedException ex)
            {
                TryDelete(tempPath);
                throw new CourseStorageException("Не удалось сохранить данные курса: " + ex.Message, ex);
            }
        }

        private static CourseSection CreateCourse(CourseItemDto? dto)
        {
            if (dto == null)
                throw new CourseStorageException("В файле данных найден пустой курс.");

            string? title = dto.Title;
            if (title == null)
                title = string.Empty;
            title = title.Trim();

            if (title.Length == 0)
                throw new CourseStorageException("В файле данных найден курс без названия.");

            if (!string.IsNullOrWhiteSpace(dto.Type) &&
                !string.Equals(dto.Type, "section", StringComparison.OrdinalIgnoreCase))
            {
                throw new CourseStorageException($"Курс «{title}» должен быть разделом (type = \"section\").");
            }

            var course = new CourseSection(title);
            FillChildren(course, dto.Children);
            return course;
        }

        private static void FillChildren(CourseSection parent, List<CourseItemDto>? children)
        {
            if (children == null)
                return;

            foreach (CourseItemDto dto in children)
            {
                string? title = dto.Title;
                if (title == null)
                    title = string.Empty;
                title = title.Trim();

                if (title.Length == 0)
                    throw new CourseStorageException("В файле данных найден элемент без названия.");

                string? type = dto.Type;
                if (type == null)
                    type = string.Empty;
                type = type.Trim().ToLowerInvariant();

                switch (type)
                {
                    case "section":
                    {
                        var section = new CourseSection(title);
                        FillChildren(section, dto.Children);
                        parent.AddChild(section);
                        break;
                    }
                    case "material":
                    {
                        if (dto.Duration == null)
                            throw new CourseStorageException($"У материала «{title}» не указана длительность.");

                        if (dto.Duration < 0)
                            throw new CourseStorageException($"У материала «{title}» отрицательная длительность.");

                        parent.AddChild(new CourseMaterial(title, dto.Duration.Value));
                        break;
                    }
                    default:
                        throw new CourseStorageException(
                            $"Неизвестный тип элемента «{dto.Type}» в файле данных. Ожидалось \"section\" или \"material\".");
                }
            }
        }

        private static CourseItemDto ToDto(ICourseItem item)
        {
            CourseSection? section = item as CourseSection;

            if (section != null)
            {
                return new CourseItemDto
                {
                    Type = "section",
                    Title = section.Title,
                    Children = section.Children.Select(ToDto).ToList()
                };
            }

            CourseMaterial? material = item as CourseMaterial;

            if (material != null)
            {
                return new CourseItemDto
                {
                    Type = "material",
                    Title = material.Title,
                    Duration = material.Duration
                };
            }

            throw new CourseStorageException($"Неизвестный тип элемента курса: {item.GetType().Name}.");
        }

        private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }

        private sealed class CourseLibraryDto
        {
            public List<CourseItemDto>? Courses { get; set; }
        }

        private sealed class CourseItemDto
        {
            public string? Type { get; set; }

            public string? Title { get; set; }

            public int? Duration { get; set; }

            public List<CourseItemDto>? Children { get; set; }
        }
    }
}
