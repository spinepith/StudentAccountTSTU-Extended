using System;
using System.Linq;

namespace StudentAccountTSTU.Models;

internal sealed record AppVersion(int Major, int Minor, int Patch, string? Prerelease = null) : IComparable<AppVersion> {
    public static bool TryParse(string? value, out AppVersion? version) {
        version = null;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var text = value.Trim();
        if (text.StartsWith('v') || text.StartsWith('V')) text = text[1..];
        var buildSplit = text.Split('+', 2);
        var versionAndPrerelease = buildSplit[0].Split('-', 2);
        var components = versionAndPrerelease[0].Split('.');
        if (components.Length != 3 ||
            !int.TryParse(components[0], out var major) ||
            !int.TryParse(components[1], out var minor) ||
            !int.TryParse(components[2], out var patch) ||
            major < 0 || minor < 0 || patch < 0)
            return false;

        var prerelease = versionAndPrerelease.Length == 2 ? versionAndPrerelease[1] : null;
        if (prerelease is not null && !IsValidPrerelease(prerelease)) return false;
        version = new AppVersion(major, minor, patch, prerelease);
        return true;
    }

    public int CompareTo(AppVersion? other) {
        if (other is null) return 1;
        var comparison = Major.CompareTo(other.Major);
        if (comparison != 0) return comparison;
        comparison = Minor.CompareTo(other.Minor);
        if (comparison != 0) return comparison;
        comparison = Patch.CompareTo(other.Patch);
        if (comparison != 0) return comparison;
        if (Prerelease is null) return other.Prerelease is null ? 0 : 1;
        if (other.Prerelease is null) return -1;

        var left = Prerelease.Split('.');
        var right = other.Prerelease.Split('.');
        for (var index = 0; index < Math.Min(left.Length, right.Length); index++) {
            var leftIsNumber = int.TryParse(left[index], out var leftNumber);
            var rightIsNumber = int.TryParse(right[index], out var rightNumber);
            if (leftIsNumber && rightIsNumber) comparison = leftNumber.CompareTo(rightNumber);
            else if (leftIsNumber != rightIsNumber) comparison = leftIsNumber ? -1 : 1;
            else comparison = string.CompareOrdinal(left[index], right[index]);
            if (comparison != 0) return comparison;
        }
        return left.Length.CompareTo(right.Length);
    }

    private static bool IsValidPrerelease(string value) {
        if (value.Length == 0) return false;
        return value.Split('.').All(identifier => identifier.Length > 0 &&
            identifier.All(character => char.IsAsciiLetterOrDigit(character) || character == '-') &&
            !(identifier.Length > 1 && identifier[0] == '0' && identifier.All(char.IsAsciiDigit)));
    }

    public override string ToString() => $"{Major}.{Minor}.{Patch}{(Prerelease is null ? string.Empty : $"-{Prerelease}")}";
}
