using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;
using DormHub.Domain.Enums;

namespace DormHub.Domain.Entities;

public class Student : BaseEntity
{
    private Student() { }

    // Tài khoản đăng nhập của sinh viên (module QR cần để tra hợp đồng)
    public Guid UserId { get; private set; }
    public string StudentCode { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public GenderType Gender { get; private set; }
    public string Faculty { get; private set; } = default!;
    public string Phone { get; private set; } = default!;
    public string Cccd { get; private set; } = default!;

    public static Student Create(string studentCode, string fullName, GenderType gender,
                                 string faculty, string phone, string cccd)
    {
        return new Student
        {
            Id = Guid.NewGuid(),
            StudentCode = studentCode,
            FullName = fullName,
            Gender = gender,
            Faculty = faculty,
            Phone = phone,
            Cccd = cccd
        };
    }

    public void LinkUser(Guid userId) => UserId = userId;

    public void Update(string fullName, string faculty, string phone)
    {
        FullName = fullName;
        Faculty = faculty;
        Phone = phone;
    }
}
