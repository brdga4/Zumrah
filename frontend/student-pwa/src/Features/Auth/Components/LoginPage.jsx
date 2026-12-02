import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Button from '../../../Components/Button';
import InputField from '../../../Components/InputField';
import { API_BASE_URL } from '../../../config';
import { setAccessToken } from '../authSession';
import { loginPasswordError, UNIVERSITY_EMAIL_PLACEHOLDER, universityEmailError } from './authValidation';
import '../authForm.css';
import './LoginPage.css';

const fieldValidators = { universityEmail: universityEmailError, password: loginPasswordError };
const loginFailureMessage = 'تعذّر تسجيل الدخول حاول مرة أخرى';

export default function LoginPage() {
  const navigate = useNavigate();
  const [values, setValues] = useState({ universityEmail: '', password: '' });
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  function handleChange({ target: { name, value } }) {
    setValues((previous) => ({ ...previous, [name]: value }));
    // Recheck visible errors while editing. Untouched fields wait for blur or submit.
    setErrors((previous) => previous[name]
      ? { ...previous, [name]: fieldValidators[name](value) }
      : previous);
    setMessage('');
  }

  function handleBlur({ target: { name, value } }) {
    setErrors((previous) => ({ ...previous, [name]: fieldValidators[name](value) }));
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setMessage('');

    const { universityEmail, password } = values;
    const nextErrors = {
      universityEmail: universityEmailError(universityEmail),
      password: loginPasswordError(password),
    };
    setErrors(nextErrors);

    const firstInvalid = Object.keys(nextErrors).find((name) => nextErrors[name]);
    if (firstInvalid) {
      event.currentTarget.elements.namedItem(firstInvalid)?.focus();
      return;
    }

    setIsLoading(true);
    try {
      const response = await fetch(`${API_BASE_URL}/api/auth/student/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ universityEmail: universityEmail.trim(), password }),
      });

      if (!response.ok) {
        // The API identifies credential failures with both the status and response code.
        const invalidCredentials =
          response.status === 401 && (await response.json())?.code === 'INVALID_CREDENTIALS';
        setMessage(invalidCredentials
          ? 'البريد الإلكتروني أو كلمة المرور غير صحيحة'
          : loginFailureMessage);
        return;
      }

      const { accessToken } = await response.json();
      if (!accessToken) {
        setMessage(loginFailureMessage);
        return;
      }

      setAccessToken(accessToken);
      navigate('/home');
    } catch {
      setMessage(loginFailureMessage);
    } finally {
      setIsLoading(false);
    }
  }

  return (
    <main className="zumrah-login" dir="rtl">
      <section className="welcome" aria-label="مرحبًا بك في زمرة">
        <div className="brand" aria-label="زُمْرَة">
          زُمْرَة
        </div>

        <div className="hero">
          <span className="eyebrow">
            مساحتك الجامعية في مكان واحد
          </span>
          <p>
            تواصل مع طلاب جامعتك واكتشف مقرراتك
            وشارك المعرفة مع مجتمع يفهم رحلتك
          </p>
        </div>

        <div className="welcome-foot">
          زمرة مجتمع جامعي يصنعه الطلاب للطلاب
        </div>
      </section>

      <section className="login-panel" aria-label="تسجيل الدخول">
        <div className="login-card">
          <h1>تسجيل الدخول</h1>

          <p className="subtitle">
            سجّل الدخول باستخدام بريدك الجامعي وكلمة المرور
            للوصول إلى حسابك في زمرة
          </p>

          <form onSubmit={handleSubmit} noValidate>
            <InputField
              id="universityEmail"
              name="universityEmail"
              label="الإيميل الجامعي"
              type="email"
              inputMode="email"
              autoComplete="username"
              dir="ltr"
              placeholder={UNIVERSITY_EMAIL_PLACEHOLDER}
              value={values.universityEmail}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.universityEmail}
            />

            <InputField
              id="password"
              name="password"
              label="كلمة المرور"
              type="password"
              autoComplete="current-password"
              placeholder="أدخل كلمة المرور"
              value={values.password}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.password}
            />

            <Button type="submit" fullWidth loading={isLoading}>
              {isLoading ? (
                <span className="login-loading">
                  <span className="login-spinner" aria-hidden="true" />
                  جاري تسجيل الدخول
                </span>
              ) : (
                "تسجيل الدخول"
              )}
            </Button>

            <div className="zumrah-field-error auth-form-error" role="alert">
              {message}
            </div>
          </form>

          <p className="account-switch">
            <span>ليس لديك حساب؟</span>{' '}
            <a href="/signup">إنشاء حساب</a>
          </p>
        </div>

      </section>
    </main>
  );
}