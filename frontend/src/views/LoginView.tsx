'use client';

import Link from 'next/link';
import { useState, type FormEvent } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Alert } from '@/components/Alert';
import { Field } from '@/components/Field';
import { toApiError } from '@/api/errors';
import { useAuth } from '@/context/AuthContext';
import { hasErrors, validateLogin, type FieldErrors, type LoginValues } from '@/lib/validation';
import { paths, safeReturnTo } from '@/routes/paths';

export function LoginView() {
  const { login } = useAuth();
  const router = useRouter();
  const returnTo = safeReturnTo(useSearchParams().get('returnTo'));

  const [values, setValues] = useState<LoginValues>({ email: '', password: '' });
  const [errors, setErrors] = useState<FieldErrors<LoginValues>>({});
  const [apiError, setApiError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const validation = validateLogin(values);
    setErrors(validation);
    if (hasErrors(validation)) return;

    setSubmitting(true);
    setApiError(null);
    try {
      await login(values.email, values.password);
      router.replace(returnTo);
    } catch (err) {
      setApiError(toApiError(err).message);
      setSubmitting(false);
    }
  };

  return (
    <>
      <h1>Log in</h1>
      {apiError && <Alert>{apiError}</Alert>}
      <form className="stack" onSubmit={handleSubmit} noValidate>
        <Field label="Email" error={errors.email}>
          <input
            type="email"
            autoComplete="email"
            value={values.email}
            onChange={(e) => setValues({ ...values, email: e.target.value })}
          />
        </Field>
        <Field label="Password" error={errors.password}>
          <input
            type="password"
            autoComplete="current-password"
            value={values.password}
            onChange={(e) => setValues({ ...values, password: e.target.value })}
          />
        </Field>
        <button type="submit" className="primary" disabled={submitting}>
          {submitting ? 'Logging in…' : 'Log in'}
        </button>
      </form>
      <p>
        No account? <Link href={paths.register}>Register</Link>
      </p>
    </>
  );
}
