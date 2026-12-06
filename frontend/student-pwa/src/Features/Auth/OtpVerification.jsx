import { API_BASE_URL } from '../../config';
import { useState } from 'react'
import Button from '../../Components/Button'
import InputField from '../../Components/InputField'
import './authForm.css'
import './OtpVerification.css'
import { useNavigate } from 'react-router-dom';
import { setAccessToken } from './authSession';

export default function OtpVerification() {
  const navigate = useNavigate()
  const [otp, setOtp] = useState('')
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  // Get the email saved during signup.
  const verificationEmail =
    sessionStorage.getItem('pendingSignupEmail') || '';

  // Normalize Arabic and Persian digits before submitting the code.
  function handleChange(event) {
    const value = event.target.value
      .replace(/[٠-٩]/g, (digit) =>
        String(digit.charCodeAt(0) - 0x0660)
      )
      .replace(/[۰-۹]/g, (digit) =>
        String(digit.charCodeAt(0) - 0x06F0)
      )
      .replace(/\D/g, '')

    setOtp(value)
    setError('')
    setMessage('')
  }

  // Verify the OTP with the backend.
  async function handleSubmit(event) {
    event.preventDefault();

    if (!otp) {
      setError('يرجى إدخال رمز التحقق');
      return;
    }

    setError('');
    setMessage('');

    try {
      const response = await fetch(
        `${API_BASE_URL}/api/auth/student/verify-email`,
        {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({
            universityEmail: verificationEmail,
            otp: otp,
          }),
        }
      );

      if (!response.ok) {
        setError('تعذر تأكيد البريد، تحقق من الرمز وحاول مجددًا');
        return;
      }

      const data = await response.json();

      // Require a JWT before saving the authenticated session.
      if (!data.accessToken) {
        setError('لم يتم استلام رمز تسجيل الدخول');
        return;
      }

      setAccessToken(data.accessToken);
      navigate('/home');
      setMessage('تم تأكيد البريد الإلكتروني بنجاح');
    } catch (error) {
      console.error('OTP verification failed:', error);
      setError('تعذر الاتصال بالخادم، حاول مجددًا');
    }
  }

  return (
    <main className="otp-page" dir="rtl">

      <section className="auth-welcome" aria-label="مرحبًا بك في زمرة">
        <div className="auth-welcome-brand" aria-label="زُمْرَة">
          زُمْرَة
        </div>
        <div className="auth-welcome-tagline">
          زمرة مجتمع جامعي يصنعه الطلاب للطلاب
        </div>
      </section>

      {/* OTP verification section */}
      <section className="otp-panel">
        <div className="otp-card">

          <h1>التحقق من البريد الجامعي</h1>

          <p className="otp-subtitle">
            أدخل رمز التحقق المرسل إلى بريدك الجامعي
          </p>

          <div className="otp-email-box">
            <span>البريد الجامعي</span>
            <strong dir="ltr">{verificationEmail}</strong>
          </div>

          <form onSubmit={handleSubmit} noValidate>

            <InputField
              id="otp-code"
              label="رمز التحقق"
              type="text"
              inputMode="numeric"
              autoComplete="one-time-code"
              placeholder="أدخل رمز التحقق"
              dir="ltr"
              value={otp}
              onChange={handleChange}
              error={error}
            />

            <Button type="submit" variant="primary" fullWidth>
              تأكيد البريد الإلكتروني
            </Button>

            <p className="otp-message" role="status">
              {message}
            </p>
          </form>

        </div>
      </section>

    </main>
  )
}
