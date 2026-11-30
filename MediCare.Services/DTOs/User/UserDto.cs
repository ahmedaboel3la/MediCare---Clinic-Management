using System;
using System.Collections.Generic;
using System.Text;


namespace MediCare.Services.DTOs.User;

public class UserDto
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string? ProfileImagePath { get; set; }
}

