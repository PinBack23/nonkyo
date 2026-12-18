using System;

namespace NOnkyo.ISCP
{
    public static class ContainerAccessor
    {
        public static IServiceProvider Container { get; set; }

        /// <summary>
        /// Liefert den registrierten Dienst oder wirft eine Exception, wenn er nicht registriert ist.
        /// </summary>
        public static T Resolve<T>(this IServiceProvider poContainer) where T : class
        {
            return poContainer.GetService(typeof(T)) as T
                ?? throw new InvalidOperationException("Service {0} is not registered.".FormatWith(typeof(T).FullName));
        }
    }
}
