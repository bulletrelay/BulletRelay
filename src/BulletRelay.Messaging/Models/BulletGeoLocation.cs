namespace BulletRelay.Messaging.Models;

/// <summary>
/// Location coordinates carried by a <see cref="BulletMessageType.Location"/> message.
/// The exact server-side field schema is not confirmed yet, so when parsing incoming
/// packets the service tries several common naming variants (see the diagnostics log).
/// <para>
/// Координаты геолокации, передаваемые в сообщении типа <see cref="BulletMessageType.Location"/>.
/// Точная схема полей на стороне сервера Bullitt пока не подтверждена — при разборе входящих
/// пакетов сервис пробует несколько распространённых вариантов именования (см. диагностический лог).
/// </para>
/// </summary>
/// <param name="Latitude">Latitude in degrees.<para>Широта в градусах.</para></param>
/// <param name="Longitude">Longitude in degrees.<para>Долгота в градусах.</para></param>
/// <param name="Accuracy">Position accuracy in metres, if known.<para>Точность определения координат в метрах, если известна.</para></param>
/// <param name="Altitude">Altitude above sea level in metres, if known.<para>Высота над уровнем моря в метрах, если известна.</para></param>
public sealed record BulletGeoLocation(double Latitude, double Longitude, double? Accuracy = null, double? Altitude = null);
