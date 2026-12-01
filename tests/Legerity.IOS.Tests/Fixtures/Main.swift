import UIKit

@main
final class SmokeApp: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    private let input = UITextField()
    private let result = UILabel()

    func application(_ application: UIApplication,
                     didFinishLaunchingWithOptions options: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        let screen = UIViewController()
        screen.view.backgroundColor = .systemBackground

        input.accessibilityIdentifier = "fixture-input"
        input.placeholder = "Enter text"
        input.borderStyle = .roundedRect
        input.autocorrectionType = .no
        input.autocapitalizationType = .none

        let submit = UIButton(type: .system)
        submit.accessibilityIdentifier = "fixture-submit"
        submit.setTitle("Submit", for: .normal)
        submit.addTarget(self, action: #selector(save), for: .touchUpInside)

        result.accessibilityIdentifier = "fixture-result"
        result.text = "Not submitted"

        let stack = UIStackView(arrangedSubviews: [input, submit, result])
        stack.axis = .vertical
        stack.spacing = 16
        stack.translatesAutoresizingMaskIntoConstraints = false
        screen.view.addSubview(stack)
        NSLayoutConstraint.activate([
            stack.topAnchor.constraint(equalTo: screen.view.safeAreaLayoutGuide.topAnchor, constant: 24),
            stack.leadingAnchor.constraint(equalTo: screen.view.leadingAnchor, constant: 24),
            stack.trailingAnchor.constraint(equalTo: screen.view.trailingAnchor, constant: -24),
            input.heightAnchor.constraint(equalToConstant: 44),
            submit.heightAnchor.constraint(equalToConstant: 44),
        ])

        let window = UIWindow(frame: UIScreen.main.bounds)
        window.rootViewController = screen
        self.window = window
        window.makeKeyAndVisible()
        return true
    }

    @objc private func save() {
        result.text = "Submitted: \(input.text ?? "")"
        input.resignFirstResponder()
    }
}
