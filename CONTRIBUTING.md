<div align="center">

# 🤝 Contributing to EyeTrainerCDDZ

First off, thank you for considering contributing to **EyeTrainerCDDZ**! It's contributions like yours that make this utility better for everyone.

[Code of Conduct](#-code-of-conduct) • [How Can I Contribute?](#-how-can-i-contribute) • [Development Guidelines](#-development-guidelines) • [Submitting a Pull Request](#-submitting-a-pull-request)

</div>

---

## 📜 Code of Conduct

By participating in this project, you agree to maintain a respectful, welcoming, and collaborative environment. Please:
- Be respectful and considerate in all communications.
- Focus on constructive criticism and collaborative problem-solving.
- Refrain from using inappropriate or abusive language in issues and PRs.

---

## 💡 How Can I Contribute?

<details>
<summary><b>🐛 Reporting Bugs (Click to expand)</b></summary>

Before opening a new bug report, please check existing issues to make sure it hasn't already been reported. When submitting a bug report, include:

1. **A Clear Title:** Summarize the issue briefly.
2. **Steps to Reproduce:** Detailed steps to recreate the issue consistently.
3. **Expected vs. Actual Behavior:** What should have happened vs. what actually happened.
4. **Environment Context:**
   - Operating System (e.g., Windows 10/11)
   - Game version of *Clone Drone in the Danger Zone*
   - Any error logs or console outputs.

</details>

<details>
<summary><b>💡 Suggesting Enhancements (Click to expand)</b></summary>

Have an idea for a new feature, memory offset fix, or UI improvement? 

1. Check existing open issues to avoid duplicates.
2. Open a feature request issue describing:
   - **The Problem:** What issue or limitation does this feature solve?
   - **The Solution:** How should the trainer implement or display this feature?
   - **Alternative Approaches:** Any other methods or options you considered.

</details>

<details>
<summary><b>🛠️ Submitting Code Improvements (Click to expand)</b></summary>

If you want to fix a bug or add a new feature yourself:
1. Fork the repository.
2. Create a feature branch (`git checkout -b feature/YourFeatureName`).
3. Commit your changes with clear, descriptive commit messages.
4. Push to your branch and submit a Pull Request (PR).

</details>

---

## 💻 Development Guidelines

Please follow the existing code structure and style across the codebase:

### 🔹 Lua / Luau Guidelines
- Use clean formatting and clear variable naming conventions.
- Keep helper scripts modular and decoupled from core payload execution logic.
- Ensure memory address offsets are documented with comments where applicable.

### 🔹 C# Guidelines
- Follow standard C# naming conventions (`PascalCase` for classes and methods, `camelCase` for local variables).
- Maintain robust exception handling around memory scanning or process attachment logic.

---

## 📥 Submitting a Pull Request (PR)

1. **Title & Summary:** Provide a concise title and a clear description of your changes.
2. **Issue Reference:** Link any related open issues (e.g., `Closes #12`).
3. **Testing:** Ensure all new features or bug fixes have been tested against the latest game builds.
4. **Clean History:** Avoid submitting unnecessary formatting changes or debug code.

---

<div align="center">
  <sub>Thank you for helping keep EyeTrainerCDDZ up to date! 👁️</sub>
</div>