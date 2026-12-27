using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;
using DormHub.Domain.Enums;

namespace DormHub.Domain.Entities;

public class Building : BaseEntity
{
    private Building() { }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public GenderType GenderPolicy { get; private set; }
    public TimeOnly CurfewTime { get; private set; }

    public static Building Create(string code, string name, GenderType genderPolicy, TimeOnly curfewTime)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Building code is required.", nameof(code));

        return new Building
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name,
            GenderPolicy = genderPolicy,
            CurfewTime = curfewTime
        };
    }

    public void ChangeCurfew(TimeOnly curfewTime) => CurfewTime = curfewTime;

    public void Update(string name, TimeOnly curfewTime)
    {
        Name = name;
        CurfewTime = curfewTime;
    }
}
