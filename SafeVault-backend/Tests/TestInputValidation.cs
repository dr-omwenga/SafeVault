using NUnit.Framework;
using SafeVault.Security;

namespace SafeVault.Tests;

[TestFixture]
public class TestInputValidation {
	[Test]
	[TestCase("' OR 1=1 --")]
	[TestCase("admin'; DROP TABLE Users; --")]
	[TestCase("' UNION SELECT * FROM Users --")]
	public void Username_SQLInjectionPayload_IsRejected(string payload) {
		var isValid = InputValidator.TryNormalizeUsername(payload, out _, out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}

	[Test]
	[TestCase("<script>alert('xss')</script>")]
	[TestCase("<img src=x onerror=alert(1)>")]
	[TestCase("javascript:alert(1)")]
	public void Username_XssPayload_IsRejected(string payload) {
		var isValid = InputValidator.TryNormalizeUsername(payload, out _, out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}

	[Test]
	[TestCase("user@example.com<script>alert(1)</script>")]
	[TestCase("javascript:alert(1)@example.com")]
	public void Email_XssPayload_IsRejected(string payload) {
		var isValid = InputValidator.TryNormalizeEmail(payload, out _, out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}

	[Test]
	[TestCase("<script>alert(1)</script>")]
	[TestCase("normal query; DROP TABLE Users;")]
	[TestCase("' OR 1=1 --")]
	public void SearchInput_MaliciousPayload_IsRejected(string payload) {
		var isValid = InputValidator.TryNormalizeSearchTerm(payload, out _, out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}

	[Test]
	public void CredentialInput_ScriptPayload_IsRejected() {
		var isValid = InputValidator.TryValidateCredentialInput("<script>admin</script>", "StrongPass123!", out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}

	[Test]
	public void ValidInputs_AreAccepted() {
		var usernameOk = InputValidator.TryNormalizeUsername("secure_user", out var username, out _);
		var emailOk = InputValidator.TryNormalizeEmail("secure.user@example.com", out var email, out _);
		var searchOk = InputValidator.TryNormalizeSearchTerm("secure", out var searchTerm, out _);
		var credentialOk = InputValidator.TryValidateCredentialInput("secure_user", "StrongPass123!", out _);
		var roleOk = InputValidator.TryNormalizeRole("ADMIN", out var role, out _);

		Assert.Multiple(() => {
			Assert.That(usernameOk, Is.True);
			Assert.That(username, Is.EqualTo("secure_user"));
			Assert.That(emailOk, Is.True);
			Assert.That(email, Is.EqualTo("secure.user@example.com"));
			Assert.That(searchOk, Is.True);
			Assert.That(searchTerm, Is.EqualTo("secure"));
			Assert.That(credentialOk, Is.True);
			Assert.That(roleOk, Is.True);
			Assert.That(role, Is.EqualTo("admin"));
		});
	}

	[Test]
	public void Role_InvalidValue_IsRejected() {
		var isValid = InputValidator.TryNormalizeRole("superuser", out _, out var error);

		Assert.That(isValid, Is.False);
		Assert.That(error, Is.Not.Empty);
	}
}

[TestFixture]
public class TestPasswordHasher {
	[Test]
	public void HashPassword_ProducesVerifiableHash() {
		var hash = PasswordHasher.HashPassword("StrongPass123!");

		Assert.That(PasswordHasher.VerifyPassword("StrongPass123!", hash), Is.True);
	}

	[Test]
	public void VerifyPassword_WrongPassword_ReturnsFalse() {
		var hash = PasswordHasher.HashPassword("StrongPass123!");

		Assert.That(PasswordHasher.VerifyPassword("WrongPassword!", hash), Is.False);
	}

	[Test]
	public void HashPassword_SamePassword_ProducesDifferentHashes() {
		// Each hash must embed a unique salt - identical passwords must not produce the same stored value.
		var hash1 = PasswordHasher.HashPassword("StrongPass123!");
		var hash2 = PasswordHasher.HashPassword("StrongPass123!");

		Assert.That(hash1, Is.Not.EqualTo(hash2));
	}

	[Test]
	public void VerifyPassword_MalformedStoredHash_ReturnsFalse() {
		Assert.That(PasswordHasher.VerifyPassword("StrongPass123!", "notavalidhash"), Is.False);
	}

	[Test]
	public void VerifyPassword_EmptyStoredHash_ReturnsFalse() {
		Assert.That(PasswordHasher.VerifyPassword("StrongPass123!", string.Empty), Is.False);
	}
}