using System.Text.RegularExpressions;

namespace Market.Domain;

/// <summary>
/// URL-фрагмент сущности каталога (продавца, категории, товара) — то, что видно в адресе
/// (<c>/category/&lt;slug&gt;</c>). Латинские буквы любого регистра, цифры, дефис и подчёркивание —
/// без пробелов и кириллицы. Регистр и повторяющиеся дефисы сохраняются как есть: адреса товаров,
/// перенесённые из внешнего источника, обязаны совпадать с исходными байт в байт (совместимость
/// публичных адресов), а не подгоняться под придуманный заранее формат.
/// </summary>
public sealed class Slug : IEquatable<Slug>
{
    private static readonly Regex Pattern = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

    private Slug(string value) => Value = value;

    /// <summary>Строковое значение slug.</summary>
    public string Value { get; }

    /// <summary>
    /// Создаёт slug из строки, проверяя формат целиком. Некорректная строка — исключение,
    /// а не молчаливая нормализация: опечатка в адресе продавца или товара обходится дороже,
    /// чем явный отказ на границе.
    /// </summary>
    /// <exception cref="ArgumentException">Строка пустая или не соответствует формату slug.</exception>
    public static Slug Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Slug не может быть пустым.", nameof(value));
        }

        if (!Pattern.IsMatch(value))
        {
            throw new ArgumentException(
                $"«{value}» не является корректным slug: только латинские буквы, цифры, дефис и подчёркивание.",
                nameof(value));
        }

        return new Slug(value);
    }

    /// <inheritdoc/>
    public bool Equals(Slug? other) => other is not null && Value == other.Value;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Slug);

    /// <inheritdoc/>
    public override int GetHashCode() => Value.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Value;
}
