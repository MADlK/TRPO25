using TRPO25_9v.Models;

namespace TRPO25_9v.Services
{
    public static class SampleCourseFactory
    {
        public static List<CourseSection> CreateCourses()
        {
            return new List<CourseSection>
            {
                CreateProgrammingCourse(),
                CreateWebCourse()
            };
        }

        private static CourseSection CreateProgrammingCourse()
        {
            var course = new CourseSection("Учебный курс");

            var introduction = new CourseSection("Введение");
            introduction.AddChild(new CourseMaterial("Цели и задачи курса", 15));
            introduction.AddChild(new CourseMaterial("Как устроен учебный курс", 10));

            var basics = new CourseSection("Основы языка C#");

            var syntax = new CourseSection("Синтаксис и типы данных");
            syntax.AddChild(new CourseMaterial("Переменные и типы", 40));
            syntax.AddChild(new CourseMaterial("Операторы и выражения", 35));
            syntax.AddChild(new CourseMaterial("Практика: калькулятор", 50));

            var controlFlow = new CourseSection("Управляющие конструкции");
            controlFlow.AddChild(new CourseMaterial("Условия и циклы", 45));
            controlFlow.AddChild(new CourseMaterial("Обработка исключений", 30));

            basics.AddChild(syntax);
            basics.AddChild(controlFlow);

            var oop = new CourseSection("Объектно-ориентированное программирование");
            oop.AddChild(new CourseMaterial("Классы и объекты", 60));
            oop.AddChild(new CourseMaterial("Наследование и полиморфизм", 55));

            var patterns = new CourseSection("Паттерны проектирования");
            patterns.AddChild(new CourseMaterial("Компоновщик (Composite)", 40));
            patterns.AddChild(new CourseMaterial("Заместитель (Proxy)", 35));
            oop.AddChild(patterns);

            var final = new CourseSection("Итоговая аттестация");
            final.AddChild(new CourseMaterial("Подготовка к зачёту", 30));
            final.AddChild(new CourseMaterial("Итоговый тест", 45));

            course.AddChild(introduction);
            course.AddChild(basics);
            course.AddChild(oop);
            course.AddChild(final);

            return course;
        }

        private static CourseSection CreateWebCourse()
        {
            var course = new CourseSection("Веб-разработка");

            var htmlCss = new CourseSection("HTML и CSS");
            htmlCss.AddChild(new CourseMaterial("Структура HTML-документа", 25));
            htmlCss.AddChild(new CourseMaterial("Современный CSS", 40));
            htmlCss.AddChild(new CourseMaterial("Адаптивная вёрстка", 35));

            var javascript = new CourseSection("JavaScript");
            javascript.AddChild(new CourseMaterial("Основы синтаксиса", 30));
            javascript.AddChild(new CourseMaterial("DOM и события", 45));

            course.AddChild(htmlCss);
            course.AddChild(javascript);

            return course;
        }
    }
}
